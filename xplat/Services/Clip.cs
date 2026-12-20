using System.Runtime.InteropServices;

namespace Matsubakira.Services;

/// <summary>
/// Выделенный текст из чужой программы (для всплывающего словаря): программа сама нажимает Ctrl+C, ждёт, пока
/// буфер обмена изменится, читает текст и возвращает прежнее содержимое буфера — все форматы, не только текст
/// (картинка, файлы, оформленный текст остаются в буфере как были). Только Windows.
/// </summary>
public static class Clip
{
    [DllImport("user32.dll", SetLastError = true)] static extern bool OpenClipboard(IntPtr owner);
    [DllImport("user32.dll")] static extern bool CloseClipboard();
    [DllImport("user32.dll")] static extern bool EmptyClipboard();
    [DllImport("user32.dll")] static extern uint EnumClipboardFormats(uint format);
    [DllImport("user32.dll")] static extern IntPtr GetClipboardData(uint format);
    [DllImport("user32.dll")] static extern IntPtr SetClipboardData(uint format, IntPtr mem);
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern uint RegisterClipboardFormat(string name);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
    [DllImport("user32.dll")] static extern uint SendInput(uint n, INPUT[] inputs, int size);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalAlloc(uint flags, UIntPtr bytes);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalLock(IntPtr mem);
    [DllImport("kernel32.dll")] static extern bool GlobalUnlock(IntPtr mem);
    [DllImport("kernel32.dll")] static extern UIntPtr GlobalSize(IntPtr mem);
    [DllImport("kernel32.dll")] static extern IntPtr GlobalFree(IntPtr mem);

    [StructLayout(LayoutKind.Sequential)] struct KEYBDINPUT { public ushort wVk, wScan; public uint dwFlags, time; public IntPtr dwExtraInfo; }
    // INPUT — объединение мыши, клавиатуры и железа; размер берём по самому большому (мышь), иначе SendInput отвергает массив
    [StructLayout(LayoutKind.Sequential)] struct MOUSEINPUT { public int dx, dy; public uint mouseData, dwFlags, time; public IntPtr dwExtraInfo; }
    [StructLayout(LayoutKind.Explicit)] struct INPUTUNION { [FieldOffset(0)] public MOUSEINPUT mi; [FieldOffset(0)] public KEYBDINPUT ki; }
    [StructLayout(LayoutKind.Sequential)] struct INPUT { public uint type; public INPUTUNION u; }

    const uint CF_UNICODETEXT = 13, GMEM_MOVEABLE = 2, INPUT_KEYBOARD = 1, KEYEVENTF_KEYUP = 2;
    const int VK_SHIFT = 0x10, VK_CONTROL = 0x11, VK_MENU = 0x12, VK_LWIN = 0x5B, VK_RWIN = 0x5C, VK_C = 0x43;
    // в «снимок» буфера идут только форматы-блоки памяти: GDI-картинки, метафайлы и «свои» форматы программ — не блоки,
    // их не скопировать; картинка всё равно сохраняется — в формате CF_DIB, из него Windows сама сделает CF_BITMAP
    static bool Copyable(uint f) => f is not (2 or 3 or 9 or 14 or 0x80 or 0x82 or 0x83 or 0x8E) && f is not (>= 0x200 and <= 0x3FF);
    const long MaxSnapshot = 64 << 20; // огромную картинку в буфере не копируем: вернём хотя бы её отсутствие, а не зависание

    /// <summary>Содержимое буфера: формат → байты.</summary>
    public sealed record Snapshot(List<(uint format, byte[] data)> Items)
    {
        public string? Text => Items.FirstOrDefault(i => i.format == CF_UNICODETEXT).data is { } d ? Unicode(d) : null;
    }

    static string Unicode(byte[] d)
    {
        var s = System.Text.Encoding.Unicode.GetString(d);
        int z = s.IndexOf('\0');
        return z >= 0 ? s[..z] : s;
    }

    /// <summary>Буфер открывается не с первого раза, если в него как раз пишет другая программа — несколько попыток.</summary>
    static async Task<bool> Open(IntPtr owner)
    {
        for (int i = 0; i < 10; i++)
        {
            if (OpenClipboard(owner)) return true;
            await Task.Delay(15);
        }
        return false;
    }

    public static async Task<Snapshot?> Save(IntPtr owner)
    {
        if (!await Open(owner)) return null;
        try
        {
            var items = new List<(uint, byte[])>();
            long total = 0;
            for (uint f = EnumClipboardFormats(0); f != 0; f = EnumClipboardFormats(f))
            {
                if (!Copyable(f)) continue;
                var h = GetClipboardData(f);
                if (h == IntPtr.Zero) continue;
                long size = (long)GlobalSize(h);
                if (size <= 0) continue;
                if ((total += size) > MaxSnapshot) return null;
                var p = GlobalLock(h);
                if (p == IntPtr.Zero) continue;
                try { var b = new byte[size]; Marshal.Copy(p, b, 0, (int)size); items.Add((f, b)); }
                finally { GlobalUnlock(h); }
            }
            return new Snapshot(items);
        }
        finally { CloseClipboard(); }
    }

    /// <summary>Вернуть сохранённое. Возвращённое не попадает второй раз в журнал буфера Windows (Win+V) — оно там уже есть.</summary>
    public static async Task Restore(Snapshot s, IntPtr owner)
    {
        if (!await Open(owner)) return;
        try
        {
            EmptyClipboard();
            foreach (var (f, data) in s.Items) Put(f, data);
            Put(RegisterClipboardFormat("CanIncludeInClipboardHistory"), new byte[4]);
            Put(RegisterClipboardFormat("CanUploadToCloudClipboard"), new byte[4]);
        }
        finally { CloseClipboard(); }
    }

    static void Put(uint format, byte[] data)
    {
        var h = GlobalAlloc(GMEM_MOVEABLE, (UIntPtr)data.Length);
        if (h == IntPtr.Zero) return;
        var p = GlobalLock(h);
        if (p == IntPtr.Zero) { GlobalFree(h); return; }
        Marshal.Copy(data, 0, p, data.Length);
        GlobalUnlock(h);
        if (SetClipboardData(format, h) == IntPtr.Zero) GlobalFree(h); // память передаётся буферу, только если он её принял
    }

    static async Task<string?> ReadText(IntPtr owner)
    {
        if (!await Open(owner)) return null;
        try
        {
            var h = GetClipboardData(CF_UNICODETEXT);
            var p = h == IntPtr.Zero ? IntPtr.Zero : GlobalLock(h);
            if (p == IntPtr.Zero) return null;
            try { return Marshal.PtrToStringUni(p); }
            finally { GlobalUnlock(h); }
        }
        finally { CloseClipboard(); }
    }

    static INPUT Key(int vk, bool up) => new() { type = INPUT_KEYBOARD, u = new INPUTUNION { ki = new KEYBDINPUT { wVk = (ushort)vk, dwFlags = up ? KEYEVENTF_KEYUP : 0 } } };

    /// <summary>
    /// Скопировать выделенное в активной программе. selected — текст выделения (null — ничего не выделено или
    /// программа не копирует), before — что было в буфере до этого (из него берём японский текст, если выделения нет).
    /// </summary>
    public static async Task<(string? selected, string? before)> CopySelection(IntPtr owner)
    {
        // пока пользователь держит Ctrl/Alt/Shift горячей клавиши, Ctrl+C превратился бы в Ctrl+Alt+C — ждём, пока отпустит
        int[] mods = { VK_SHIFT, VK_CONTROL, VK_MENU, VK_LWIN, VK_RWIN };
        for (int i = 0; i < 25 && mods.Any(m => GetAsyncKeyState(m) < 0); i++) await Task.Delay(20);
        var snap = await Save(owner);
        uint seq = GetClipboardSequenceNumber();
        // всё ещё зажатые клавиши отпускаем сами; отпустить Alt без другой клавиши — открыть меню программы, поэтому сначала Ctrl
        var keys = new List<INPUT> { Key(VK_CONTROL, false) };
        keys.AddRange(mods.Where(m => m != VK_CONTROL && GetAsyncKeyState(m) < 0).Select(m => Key(m, true)));
        keys.AddRange(new[] { Key(VK_C, false), Key(VK_C, true), Key(VK_CONTROL, true) });
        SendInput((uint)keys.Count, keys.ToArray(), Marshal.SizeOf<INPUT>());
        // программы копируют по-разному: браузер — сразу, PDF-просмотрщик или игра — за пару сотен миллисекунд
        for (int i = 0; i < 25 && GetClipboardSequenceNumber() == seq; i++) await Task.Delay(20);
        if (GetClipboardSequenceNumber() == seq) return (null, snap?.Text);
        await Task.Delay(30); // программа может класть в буфер несколько форматов по очереди
        var text = await ReadText(owner);
        if (snap != null) await Restore(snap, owner);
        return (text, snap?.Text);
    }
}
