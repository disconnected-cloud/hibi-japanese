using System.IO;
using System.Net.Http;
using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Platform;
using Matsubakira.Services;
using Microsoft.Web.WebView2.Core;

namespace Matsubakira.Views;

/// <summary>
/// Встроенный браузер для превью постов — страница внутри приложения: Pinterest с запросом «баннеры для постов», назад/вперёд, адрес.
/// Правой кнопкой по картинке — «Скачать картинку»: в «Изображения\Kotodama превью», с Pinterest — в полном размере.
/// Движок — WebView2 (Edge), он есть в Windows 10/11; профиль браузера — в папке программы, вход в Pinterest запоминается.
/// </summary>
public sealed class PreviewBrowser : UserControl, IPage
{
    public string Title => "Превью для постов";
    public const string Home = "https://www.pinterest.com/search/pins/?q=";
    public static string Folder => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), "Kotodama превью");
    static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(30) };

    readonly WebHost _web = new();
    readonly TextBox _address = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 13 };
    readonly TextBlock _status = U.T("", "Muted", 12);

    /// <summary>Открыть страницу с поиском превью.</summary>
    public static void Open(string query = "баннеры для постов") => Shell.Open(new PreviewBrowser(Home + Uri.EscapeDataString(query)));

    public PreviewBrowser(string url)
    {

        Button Nav(string glyph, string tip, Action a) => new Button { Content = glyph, Classes = { "IconButton" }, FontFamily = U.R<FontFamily>("Icons"), VerticalAlignment = VerticalAlignment.Center }
            .Also(b => { b.Click += (_, _) => a(); b.Tip(tip); });
        _address.KeyDown += (_, e) => { if (e.Key == Avalonia.Input.Key.Enter) Go(_address.Text ?? ""); };
        var bar = U.Cols("auto", "auto", "auto", "*", "auto", "auto");
        bar.Margin = new Thickness(16, 4, 16, 8);
        bar.Children.Add(Nav("", "Назад", () => _web.Core?.GoBack()));
        bar.Children.Add(Nav("", "Вперёд", () => _web.Core?.GoForward()).Col(1));
        bar.Children.Add(Nav("", "Обновить", () => _web.Core?.Reload()).Col(2));
        bar.Children.Add(_address.M(8, 0, 8, 0).Col(3));
        bar.Children.Add(U.Btn("Баннеры для постов", () => _web.Go(Home + Uri.EscapeDataString("баннеры для постов")), "", "").CenterV().M(0, 0, 8, 0).Col(4));
        bar.Children.Add(U.Btn("Папка с картинками", OpenFolder, "", "").CenterV().Col(5));
        var hint = U.Cols("*", "auto");
        hint.Margin = new Thickness(20, 0, 20, 8);
        hint.Children.Add(U.T("Правой кнопкой по картинке — «Скачать картинку»: сохранится в «Изображения → Kotodama превью».", "Muted", 12).CenterV());
        hint.Children.Add(_status.CenterV().Col(1));

        var dock = new DockPanel();
        DockPanel.SetDock(bar, Dock.Top); dock.Children.Add(bar);
        DockPanel.SetDock(hint, Dock.Top); dock.Children.Add(hint);
        dock.Children.Add(new Border { CornerRadius = new CornerRadius(12), ClipToBounds = true, Margin = new Thickness(16, 0, 16, 16), Child = _web });
        Content = dock;

        _web.Ready += core =>
        {
            core.SourceChanged += (_, _) => _address.Text = core.Source;
            // ссылки «в новом окне» — здесь же, а не в отдельном окне Edge
            core.NewWindowRequested += (_, e) => { e.Handled = true; core.Navigate(e.Uri); };
            core.ContextMenuRequested += (_, e) => AddDownload(core, e);
#if DEBUG
            // проверка: KOTODAMA_OUT=папка — снимок страницы после загрузки и скачивание первой картинки
            if (Environment.GetEnvironmentVariable("KOTODAMA_OUT") is { } outDir)
                core.NavigationCompleted += async (_, _) =>
                {
                    await Task.Delay(4000);
                    using (var f = File.Create(Path.Combine(outDir, "browser.png"))) await core.CapturePreviewAsync(CoreWebView2CapturePreviewImageFormat.Png, f);
                    var src = await core.ExecuteScriptAsync("(document.querySelector('img[src*=\"pinimg\"]')||{}).src||''");
                    src = System.Text.Json.JsonSerializer.Deserialize<string>(src) ?? "";
                    string log = "src=" + src;
                    try { log += "\nsaved=" + (src.Length > 0 ? await Save(src) : "-"); } catch (Exception ex) { log += "\nerr=" + ex.Message; }
                    File.WriteAllText(Path.Combine(outDir, "browser.txt"), log);
                };
#endif
        };
        _web.Failed += () => _status.Text = "Браузер не запустился: нужен Microsoft Edge WebView2 (есть в Windows 10/11 с обновлениями)";
        _web.Go(url);
    }

    void Go(string text)
    {
        text = text.Trim();
        if (text.Length == 0) return;
        // не адрес — ищем на Pinterest
        _web.Go(Uri.TryCreate(text, UriKind.Absolute, out var u) && u.Scheme is "http" or "https" ? u.ToString()
            : text.Contains('.') && !text.Contains(' ') ? "https://" + text : Home + Uri.EscapeDataString(text));
    }

    void AddDownload(CoreWebView2 core, CoreWebView2ContextMenuRequestedEventArgs e)
    {
        var t = e.ContextMenuTarget;
        if (t.Kind != CoreWebView2ContextMenuTargetKind.Image || !t.HasSourceUri) return;
        var src = t.SourceUri;
        var item = core.Environment.CreateContextMenuItem("Скачать картинку в Kotodama", null, CoreWebView2ContextMenuItemKind.Command);
        item.CustomItemSelected += (_, _) => Avalonia.Threading.Dispatcher.UIThread.Post(() => _ = Download(src));
        e.MenuItems.Insert(0, item);
        e.MenuItems.Insert(1, core.Environment.CreateContextMenuItem("", null, CoreWebView2ContextMenuItemKind.Separator));
    }

    /// <summary>Pinterest показывает уменьшенные копии (236x, 474x) — сначала пробуем оригинал, потом 736x.</summary>
    public static IEnumerable<string> Candidates(string src)
    {
        var m = System.Text.RegularExpressions.Regex.Match(src, @"^(https://i\.pinimg\.com/)\d+x(?:\d+)?(?:_RS)?(/.+)$");
        if (m.Success)
        {
            yield return m.Groups[1].Value + "originals" + m.Groups[2].Value;
            yield return m.Groups[1].Value + "736x" + m.Groups[2].Value;
        }
        yield return src;
    }

    async Task Download(string src)
    {
        _status.Text = "Скачиваю…";
        try
        {
            var path = await Save(src);
            _status.Text = "Сохранено: " + Path.GetFileName(path);
        }
        catch (Exception ex) { CrashReport.Warn("Браузер: скачать картинку", ex); _status.Text = "Не удалось скачать картинку"; }
    }

    /// <summary>Скачать картинку в папку превью; путь сохранённого файла.</summary>
    public static async Task<string> Save(string src)
    {
        ProgressStore.EnsureNetworkAllowed();
        byte[]? data = null; string? mime = null, used = null;
        if (src.StartsWith("data:image/", StringComparison.Ordinal) && src.IndexOf(";base64,", StringComparison.Ordinal) is var b64 and > 0)
        {
            data = Convert.FromBase64String(src[(b64 + 8)..]); mime = src[5..b64]; used = "image";
        }
        else
            foreach (var url in Candidates(src))
            {
                using var r = await Http.GetAsync(url);
                if (!r.IsSuccessStatusCode) continue;
                mime = r.Content.Headers.ContentType?.MediaType;
                if (mime?.StartsWith("image/") != true) continue;
                data = await r.Content.ReadAsByteArrayAsync();
                used = url;
                break;
            }
        if (data == null || used == null) throw new InvalidOperationException("картинка недоступна: " + src);
        var ext = mime switch { "image/png" => ".png", "image/webp" => ".webp", "image/gif" => ".gif", _ => ".jpg" };
        Directory.CreateDirectory(Folder);
        var name = Path.GetFileNameWithoutExtension(new Uri(used.StartsWith("http") ? used : "https://x/image").AbsolutePath);
        if (name.Length is 0 or > 40) name = "превью";
        var path = Path.Combine(Folder, $"{DateTime.Now:yyyy-MM-dd HH-mm-ss} {name}{ext}");
        await File.WriteAllBytesAsync(path, data);
        return path;
    }

    static void OpenFolder()
    {
        Directory.CreateDirectory(Folder);
        try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(Folder) { UseShellExecute = true }); }
        catch (Exception e) { CrashReport.Warn("Папка превью", e); }
    }

    /// <summary>Окно WebView2 внутри Avalonia: дочернее окно Windows, размер — по размеру элемента.</summary>
    sealed class WebHost : NativeControlHost
    {
        CoreWebView2Controller? _ctl;
        IntPtr _hwnd;
        string? _pending;
        public CoreWebView2? Core => _ctl?.CoreWebView2;
        public event Action<CoreWebView2>? Ready;
        public event Action? Failed;

        public void Go(string url) { if (Core is { } c) c.Navigate(url); else _pending = url; }

        protected override IPlatformHandle CreateNativeControlCore(IPlatformHandle parent)
        {
            var h = base.CreateNativeControlCore(parent);
            _hwnd = h.Handle;
            _ = Init();
            return h;
        }

        async Task Init()
        {
            try
            {
                var env = await CoreWebView2Environment.CreateAsync(null, Path.Combine(ProgressStore.Folder, "browser"));
                // профиль ещё держит браузер прошлого запуска (например, после сбоя) — он закрывается за пару секунд
                for (int tries = 0; ; tries++)
                    try { _ctl = await env.CreateCoreWebView2ControllerAsync(_hwnd); break; }
                    catch (COMException e) when (e.HResult == unchecked((int)0x800700AA) && tries < 4) { await Task.Delay(1500); }
                Resize();
                Ready?.Invoke(_ctl.CoreWebView2);
                if (_pending != null) { _ctl.CoreWebView2.Navigate(_pending); _pending = null; }
            }
            catch (Exception e)
            {
                CrashReport.Warn("Браузер: WebView2", e);
                Failed?.Invoke();
            }
        }

        [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr hwnd, out RECT r);

        void Resize()
        {
            if (_ctl == null || _hwnd == IntPtr.Zero || !GetClientRect(_hwnd, out var r)) return;
            _ctl.Bounds = new System.Drawing.Rectangle(0, 0, r.Right - r.Left, r.Bottom - r.Top);
        }

        protected override Size ArrangeOverride(Size finalSize)
        {
            var s = base.ArrangeOverride(finalSize);
            Avalonia.Threading.Dispatcher.UIThread.Post(Resize, Avalonia.Threading.DispatcherPriority.Background);
            return s;
        }

        protected override void DestroyNativeControlCore(IPlatformHandle control)
        {
            _ctl?.Close(); _ctl = null;
            base.DestroyNativeControlCore(control);
        }
    }
}
