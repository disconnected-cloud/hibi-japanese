using System.Runtime.InteropServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>Слово всплывающего словаря: как написано в тексте, статья словаря, перевод (из курса, если слово там есть).</summary>
public sealed record PopWord(string Surface, DictEntry E, string Ru, Word? Course)
{
    /// <summary>Id карточки: слово из курса учится своей карточкой, остальные — из «Моих слов».</summary>
    public string CardId => Course?.Id ?? E.Id;
    public bool InCards => ProgressStore.Card(CardId) != null || JDict.InStudy(E);
}

/// <summary>
/// Всплывающий словарь: выдели японский текст в любой программе (браузер, PDF, игра, Telegram) и нажми Ctrl+Alt+J —
/// рядом с курсором всплывёт окошко: текст разобран на слова, у каждого чтение, латиница, ударение, перевод,
/// озвучка и «в карточки». Выделенное берётся через буфер обмена (Clip), прежнее содержимое буфера возвращается;
/// ничего не выделено — разбирается японский текст из буфера. Работает и когда окно свёрнуто в трей. Только Windows.
/// </summary>
public static class QuickDict
{
    const int HotkeyId = 0x4B44, WM_HOTKEY = 0x0312, MOD_ALT = 1, MOD_CONTROL = 2, MOD_SHIFT = 4, MOD_NOREPEAT = 0x4000;
    [DllImport("user32.dll")] static extern bool RegisterHotKey(IntPtr hwnd, int id, int mods, int vk);
    [DllImport("user32.dll")] static extern bool UnregisterHotKey(IntPtr hwnd, int id);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out POINT p);
    [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr hwnd, out RECT r);
    [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
    [StructLayout(LayoutKind.Sequential)] struct RECT { public int Left, Top, Right, Bottom; }

    /// <summary>Сочетания на выбор. Ctrl+Alt+J — с версии 8.1 и ни с чем частым не совпадает; Ctrl+Shift+Space в Word и редакторах кода занято.</summary>
    public static readonly (string id, string title, int mods, int vk)[] Hotkeys =
    {
        ("ctrl+alt+j", "Ctrl+Alt+J", MOD_CONTROL | MOD_ALT, 'J'),
        ("ctrl+shift+space", "Ctrl+Shift+Space", MOD_CONTROL | MOD_SHIFT, 0x20),
        ("ctrl+alt+space", "Ctrl+Alt+Space", MOD_CONTROL | MOD_ALT, 0x20),
    };

    /// <summary>Выбранное сочетание (неизвестное значение из старых настроек — первое).</summary>
    public static (string id, string title, int mods, int vk) Hotkey => Hotkeys.FirstOrDefault(h => h.id == ProgressStore.P.PopupDictKey) is { id: not null } h ? h : Hotkeys[0];

    /// <summary>Сочетание действительно работает (false — словарь выключен или сочетание занято другой программой).</summary>
    public static bool Registered { get; private set; }
    /// <summary>Окно программы подключено к сочетанию (в проверках и снимках — нет).</summary>
    public static bool Available => _hwnd != IntPtr.Zero;

    const int MaxWords = 40;       // в окошке — первые 40 слов (видно около десятка, остальные прокруткой)
    const int MaxText = 600;       // длинное выделение разбирается по началу; целиком — в «Своём тексте»

    static Window? _main, _popup;
    static IntPtr _hwnd;
    static bool _busy;

    public static void Init(Window main)
    {
        if (!OperatingSystem.IsWindows() || main.TryGetPlatformHandle()?.Handle is not { } hwnd || hwnd == IntPtr.Zero) return;
        _main = main;
        _hwnd = hwnd;
        Win32Properties.AddWndProcHookCallback(main, (IntPtr h, uint msg, IntPtr w, IntPtr l, ref bool handled) =>
        {
            if (msg == WM_HOTKEY && (int)w == HotkeyId) { handled = true; _ = Lookup(); }
            return IntPtr.Zero;
        });
        main.Closed += (_, _) => { if (Registered) UnregisterHotKey(hwnd, HotkeyId); Registered = false; _popup?.Close(); };
        Apply();
    }

    /// <summary>Включить/выключить сочетание по настройкам (вызывается и из Настроек — без перезапуска).</summary>
    public static bool Apply()
    {
        if (_hwnd == IntPtr.Zero) return false;
        if (Registered) UnregisterHotKey(_hwnd, HotkeyId);
        var k = Hotkey;
        Registered = ProgressStore.P.PopupDict && RegisterHotKey(_hwnd, HotkeyId, k.mods | MOD_NOREPEAT, k.vk); // false — сочетание занято другой программой
        return Registered;
    }

    public static bool HasJapanese(string? s) => s != null && s.Any(c => Reading.IsKanji(c) || c is >= 'ぁ' and <= 'ヿ');

    // служебные слова каной — у каждого своя строчка только мешала бы: частицы, связка, вспомогательные глаголы
    static readonly HashSet<string> Grammar = new()
    {
        "から", "まで", "より", "けど", "けれど", "ので", "のに", "って", "でも", "だけ", "しか", "など", "ほど", "くらい", "ぐらい",
        "です", "でした", "でしょう", "だった", "だろう", "ます", "ました", "ません", "ましょう", "ている", "ています", "ていた",
        "いる", "います", "いた", "いました", "ある", "あります", "する", "します", "した", "しました", "して", "している", "しています",
        "ない", "なかった", "なく", "たい", "たら", "れば", "られる", "させる", "という", "ような", "ように", "こと", "もの", "これ", "それ",
    };

    const string Particles = "はがをにでともへのやかねよな";
    static bool Hiragana(string s) => s.Length > 0 && s.All(c => c is >= 'ぁ' and <= 'ゖ' or 'ー');

    /// <summary>
    /// Текст → слова для окошка: по порядку, без повторов, в словарной форме (食べました → 食べる), без частиц и
    /// знаков. Кандзи и катакана — из разбора «Своего текста»; кана между ними делится заново: самый длинный разбор
    /// по словарю склеивал частицу со следующим словом (コーヒーはとても → «はと», голубь), поэтому здесь берутся только
    /// частые слова, а частица сразу после слова отрезается. Служебные слова (です, ます, から, しています…) не показываются.
    /// </summary>
    public static List<PopWord> Words(string text, int max = MaxWords)
    {
        var res = new List<PopWord>();
        if (!JDict.Loaded || !HasJapanese(text)) return res;
        if (text.Length > MaxText) text = text[..MaxText];
        var seen = new HashSet<string>();
        void Add(string surface, DictEntry e, bool kanji)
        {
            // слово написано каной (とても, コーヒー) — и показываем каной, а не редким написанием 迚も, 珈琲
            if (!kanji && e.Kanji.Length > 0) e = e with { Kanji = "" };
            if (res.Count >= max || !seen.Add(e.Id)) return;
            var course = Db.Words.FirstOrDefault(w => w.Jp == e.Jp && Kana.ToHiragana(w.Kana) == Kana.ToHiragana(e.Kana));
            res.Add(new PopWord(surface, e, course?.Ru ?? OwnTextPage.Gloss(e.Pretty), course));
        }
        void KanaRun(string run, bool afterWord)
        {
            if (Grammar.Contains(run)) return;
            if (afterWord && run.Length > 1 && Particles.Contains(run[0])) run = run[1..];   // 猫が好き: が — частица, а не начало слова
            for (int i = 0; i < run.Length;)
            {
                int len = 0;
                DictEntry? hit = null;
                for (int l = Math.Min(8, run.Length - i); l >= 2 && len == 0; l--)
                {
                    var s = run.Substring(i, l);
                    if (Grammar.Contains(s)) len = l;
                    else if (JDict.Lookup(s) is { Common: true } e) { len = l; hit = e; }
                }
                if (hit != null) Add(run.Substring(i, len), hit, false);
                i += Math.Max(1, len);
            }
        }

        foreach (var s in ReaderPage.ParseOwn(text).Sentences)
        {
            var run = new System.Text.StringBuilder();
            bool afterWord = false;
            foreach (var tok in s.Tokens)
            {
                if (Hiragana(tok.Surface)) { run.Append(tok.Surface); continue; }
                if (run.Length > 0) { KanaRun(run.ToString(), afterWord); run.Clear(); }
                afterWord = false;
                if (tok.Pos == "記号" || !HasJapanese(tok.Surface)) continue;
                afterWord = true;
                bool kanji = tok.Lemma.Any(Reading.IsKanji), kata = tok.Lemma.Length >= 2 && tok.Lemma.All(c => c is >= 'ァ' and <= 'ヺ' or 'ー');
                if ((kanji || kata) && JDict.Lookup(tok.Lemma) is { } e) Add(tok.Surface, e, kanji);
            }
            if (run.Length > 0) KanaRun(run.ToString(), afterWord);
            if (res.Count >= max) break;
        }
        return res;
    }

    /// <summary>В карточки: слово из курса — его карточкой, остальные — в «Мои слова»; новая карточка сразу в повторении.</summary>
    public static void AddToCards(PopWord w)
    {
        if (w.Course == null) JDict.AddToStudy(w.E);
        ProgressStore.P.Cards.TryAdd(w.CardId, new SrsCard());
        ProgressStore.Notify();
    }

    static async Task Lookup()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            var (selected, before) = await Clip.CopySelection(_hwnd);
            // выделение без японского (или его нет) — разбираем японский текст из буфера
            var text = HasJapanese(selected) ? selected! : HasJapanese(before) ? before! : "";
            GetCursorPos(out var p);
            await Show(text.Trim(), new PixelPoint(p.X, p.Y));
        }
        catch (Exception e) { CrashReport.Warn("Всплывающий словарь", e); }
        finally { _busy = false; }
    }

    static async Task Show(string text, PixelPoint cursor)
    {
        _popup?.Close();
        var w = new Window
        {
            SystemDecorations = SystemDecorations.BorderOnly, Topmost = true, ShowInTaskbar = false, SizeToContent = SizeToContent.WidthAndHeight,
            CanResize = false, Background = U.B("Surface"), Title = "Hibi — словарь", WindowStartupLocation = WindowStartupLocation.Manual,
            Position = new PixelPoint(cursor.X + 14, cursor.Y + 14),
            Content = new Border { Padding = new Thickness(18), Child = U.T(JDict.Loaded ? "Разбираю…" : "Открываю словарь…", "Muted") },
        };
        w.KeyDown += (_, e) => { if (e.Key == Key.Escape) w.Close(); };
        w.Deactivated += (_, _) => w.Close();   // щелчок в другом месте
        // окошко целиком на экране того монитора, где курсор (и при разном масштабе мониторов)
        w.Opened += (_, _) => Place(w, cursor);
        w.SizeChanged += (_, _) => Place(w, cursor);
        // увёл мышь далеко от окошка — закрыть
        var away = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        away.Tick += (_, _) => { if (FarAway(w)) w.Close(); };
        w.Closed += (_, _) => { away.Stop(); if (_popup == w) _popup = null; };
        _popup = w;
        w.Show();
        w.Activate();
        away.Start();

        // разбор и первая распаковка словаря ударений — в фоне, окошко тем временем уже на экране
        await JDict.LoadAsync();
        var words = await Task.Run(() => { Pitch.Preload(); return Words(text); });
        if (!w.IsVisible) return; // закрыли, пока грузился словарь
        w.Content = Card(text, words, w.Close);
    }

    static void Place(Window w, PixelPoint cursor)
    {
        var scr = w.Screens.ScreenFromPoint(cursor) ?? w.Screens.Primary;
        if (scr == null) return;
        var a = scr.WorkingArea;
        var size = (w.FrameSize ?? w.ClientSize) * scr.Scaling;
        int pw = (int)Math.Ceiling(size.Width), ph = (int)Math.Ceiling(size.Height), gap = (int)(14 * scr.Scaling);
        int x = cursor.X + gap, y = cursor.Y + gap;
        if (x + pw > a.Right) x = cursor.X - gap - pw;     // справа не помещается — слева от курсора
        if (y + ph > a.Bottom) y = cursor.Y - gap - ph;    // снизу не помещается — над курсором
        x = Math.Clamp(x, a.X, Math.Max(a.X, a.Right - pw));
        y = Math.Clamp(y, a.Y, Math.Max(a.Y, a.Bottom - ph));
        if (w.Position != new PixelPoint(x, y)) w.Position = new PixelPoint(x, y);
    }

    static bool FarAway(Window w)
    {
        if (w.TryGetPlatformHandle()?.Handle is not { } h || !GetWindowRect(h, out var r) || !GetCursorPos(out var p)) return false;
        int dx = Math.Max(0, Math.Max(r.Left - p.X, p.X - r.Right)), dy = Math.Max(0, Math.Max(r.Top - p.Y, p.Y - r.Bottom));
        return Math.Max(dx, dy) > 220 * w.RenderScaling;
    }

    /// <summary>Содержимое окошка (отдельно от окна — для снимка экрана в отладке).</summary>
    public static Control Card(string text, List<PopWord> words, Action? close = null)
    {
        var sp = new StackPanel { Width = 400 };
        var head = U.Cols("*", "auto");
        head.Children.Add(U.T($"СЛОВАРЬ · {Hotkey.title}", "Overline").CenterV());
        if (close != null)
            head.Children.Add(new Button { Classes = { "IconButton" }, Content = "", Width = 28, Height = 28, FontSize = 11 }.Also(b => b.Click += (_, _) => close()).Tip("Закрыть (Esc)").Col(1));
        sp.Children.Add(head);
        if (text.Length > 0)
            sp.Children.Add(U.Jp(text.Length > 60 ? text[..60].TrimEnd() + "…" : text.ReplaceLineEndings(" "), 13, U.B("Muted")).Also(t => { t.TextWrapping = TextWrapping.Wrap; t.MaxLines = 2; }).M(0, 4, 0, 6));

        if (words.Count == 0)
            sp.Children.Add(U.T(text.Length == 0
                ? $"Выдели японский текст в любой программе и нажми {Hotkey.title}. Ничего не выделено — разберу японский текст из буфера обмена."
                : "Слов из словаря здесь не нашлось — может быть, это имя или текст не на японском.", "Body", 13.5).Also(t => t.TextWrapping = TextWrapping.Wrap).M(0, 6, 0, 0));
        else
        {
            var list = new StackPanel { Margin = new Thickness(0, 0, 14, 0) }; // справа место под полосу прокрутки
            foreach (var w in words) list.Children.Add(Row(w));
            sp.Children.Add(new ScrollViewer { Content = list, MaxHeight = 460, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
        }
        // длинный текст — целиком в «Свой текст»: там все слова, знакомые/новые и урок из них
        if (text.Length > MaxText || words.Count >= MaxWords)
            sp.Children.Add(U.Btn("Весь текст — в «Свой текст»", () => { close?.Invoke(); Tray.ShowWindow(); Shell.Open(new OwnTextPage(text)); }, "Ghost")
                .Also(b => b.HorizontalAlignment = HorizontalAlignment.Left).M(0, 8, 0, 0));
        return new Border { Padding = new Thickness(16, 12, 12, 14), Child = sp };
    }

    static Control Row(PopWord w)
    {
        var e = w.E;
        bool hasKanji = e.Jp != e.Kana;
        var left = new StackPanel();
        var word = new WrapPanel();
        word.Children.Add(U.Jp(e.Jp, 22).CenterV().M(0, 0, 10, 0));
        // чтение — рисунком ударения (в нём та же кана), а нет ударения в словаре — просто каной
        if (Pitch.Pattern(e.Jp, e.Kana) is { } pat) word.Children.Add(new Controls.AccentView(pat, compact: true).CenterV().M(0, 0, 6, 0));
        else if (hasKanji) word.Children.Add(U.Jp(e.Kana, 14, U.B("Accent")).CenterV().M(0, 0, 8, 0));
        word.Children.Add(U.T(e.Romaji, "Muted", 12).CenterV());
        left.Children.Add(word);
        // в тексте слово в другой форме: 食べました → 食べる, 美味しかった → 美味しい
        if (w.Surface != e.Jp && w.Surface != e.Kana) left.Children.Add(U.T($"в тексте: {w.Surface}", "Muted", 11.5, U.B("Faint")));
        left.Children.Add(U.T(w.Ru, "Body", 13).Also(t => { t.TextWrapping = TextWrapping.Wrap; t.MaxLines = 3; }).M(0, 2, 0, 0));

        bool inCards = w.InCards;
        var add = U.Btn(inCards ? "в карточках" : "+ в карточки", () => { }, "Outline");
        add.FontSize = 12; add.Padding = new Thickness(8, 3); add.IsEnabled = !inCards;
        add.Click += (_, _) => { AddToCards(w); add.Content = "✓ в карточках"; add.IsEnabled = false; };
        var right = U.Row(4, U.SpeakBtnSmall(e.Kana), add);
        right.VerticalAlignment = VerticalAlignment.Top;

        var g = U.Cols("*", "auto");
        g.Children.Add(left);
        g.Children.Add(right.M(10, 4, 0, 0).Col(1));
        return new Border { BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 8, 4, 8), Child = g };
    }
}
