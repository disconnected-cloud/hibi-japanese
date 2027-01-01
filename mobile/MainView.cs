using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Matsubakira.Controls;
using Matsubakira.Phone;
using Matsubakira.Services;
using Matsubakira.Views;

namespace Matsubakira;

/// <summary>
/// Телефонная оболочка Hibi (Android и окно-превью телефона на компьютере): верхняя строка с заголовком и «Назад»,
/// страница, нижние вкладки под большой палец. Открытые поверх карточки — листом снизу.
/// Тот же открытый интерфейс, что у компьютерной MainView, — страницы общие.
/// </summary>
public sealed class MainView : UserControl
{
    // ─────────── Вкладки ───────────
    sealed record Tab(string Key, string Icon, string Label);
    static readonly Tab[] Tabs =
    {
        new("home", "home", "Главная"),
        new("path", "path", "Путь"),
        new("review", "review", "Повтор"),
        new("dict", "jisho", "Словарь"),
        new("more", "grid", "Разделы"),
    };

    /// <summary>Разделы: вкладки и всё, что открывается из «Разделов» как корень (без «Назад» к плиткам — к ним ведёт вкладка).</summary>
    static readonly Dictionary<string, Func<Control>> Factories = new()
    {
        ["home"] = () => new PhoneHome(),
        ["path"] = () => new PathPage(),
        ["review"] = ReviewPage.Create,
        ["dict"] = () => new DictPage(),
        ["more"] = () => new PhoneMore(),
        ["stats"] = () => new StatsPage(),
        ["kana"] = () => new KanaPage(),
        ["words"] = () => new WordsPage(),
        ["kanji"] = () => new KanjiPage(),
        ["grammar"] = () => new GrammarPage(),
        ["speech"] = () => new SpeechPage(),
        ["dialogs"] = () => new DialogsPage(),
        ["settings"] = () => new SettingsPage(),
        ["trainers"] = () => new TrainersPage(),
        ["reader"] = () => new ReaderPage(),
        ["japan"] = () => new JapanPage(),
        ["quests"] = () => new QuestsPage(),
        ["journal"] = () => new JournalPage(),
        ["mytests"] = () => new MyTestsPage(),
    };

    readonly Grid _root = new();
    readonly Grid _frame = new() { RowDefinitions = new RowDefinitions("Auto,*,Auto") };
    readonly ContentControl _host = new() { Focusable = false, ClipToBounds = true };
    readonly TranslateTransform _hostShift = new();
    readonly List<Control> _stack = new();
    readonly Dictionary<string, Control> _roots = new();
    readonly List<string> _rootOrder = new();
    readonly Dictionary<Control, double> _scrollY = new();
    string _rootKey = "home";
    string _tabKey = "home";

    // верхняя строка
    readonly Border _bar = new();
    readonly Button _back = new();
    readonly TextBlock _title = new();
    readonly StackPanel _barRight = new() { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _streak = new();
    Control? _flame;
    int _shownStreak = -1;

    // нижние вкладки
    readonly Border _tabs = new();
    readonly Dictionary<string, (Border pill, SolidColorBrush ink, TextBlock label)> _tabItems = new();
    readonly Border _dueBadge = new();
    readonly TextBlock _dueText = new();

    // тост и листы
    readonly Border _toast = new();
    // аудиоплеер играет, а ты ушёл в другой раздел — мини-плеер над вкладками
    readonly MiniPlayer _mini = new() { Margin = new Thickness(8, 0, 8, 10) };
    readonly TextBlock _toastJp = new(), _toastText = new();
    Grid? _overlay;
    Action? _overlayClosed;
    bool _statsPending;
    Thickness _safe;
    double _keyboard;

    /// <summary>Ширина экрана в dp — для страниц, которым важно, сколько колонок поместится.</summary>
    public static double ScreenWidth { get; private set; } = 393;

    public Control? PendingExpand;

    public MainView()
    {
        U.Phone = true;
        PhoneFit.Install();
        Shell.Main = this;
        Background = U.B("Bg");
        ProgressStore.Replaced += () => Dispatcher.UIThread.Post(() => { _roots.Clear(); _rootOrder.Clear(); NavigateRoot(_rootKey); });

        _host.RenderTransform = _hostShift;
        _frame.Children.Add(BuildBar());
        _frame.Children.Add(_host.RowAt(1));
        _frame.Children.Add(BuildTabs().RowAt(2));
        _frame.Children.Add(_mini.RowAt(1));
        _frame.Children.Add(BuildToast().RowAt(1));
        _root.Children.Add(_frame);
        Content = _root;

        ProgressStore.Changed += () =>
        {
            if (_statsPending) return;
            _statsPending = true;
            Dispatcher.UIThread.Post(() => { _statsPending = false; UpdateStats(); }, DispatcherPriority.Background);
        };
        SizeChanged += (_, e) => { ScreenWidth = U.PhoneWidth = e.NewSize.Width; };
        AttachedToVisualTree += OnAttached;
        WordClick.Attach(this); // перевод слова по нажатию
    }

    bool _opened;
    void OnAttached(object? s, VisualTreeAttachmentEventArgs e)
    {
        if (_opened || TopLevel.GetTopLevel(this) is not { } top) return;
        _opened = true;
        // системная «Назад» (жест или кнопка): закрыть лист → шаг назад → на главную → свернуть приложение
        top.BackRequested += (_, a) => a.Handled = HandleBack();
        top.AddHandler(KeyDownEvent, (_, k) => { if (k.Key == Key.Escape && HandleBack()) k.Handled = true; }, RoutingStrategies.Tunnel);
        if (top.InsetsManager is { } im)
        {
            try
            {
                im.DisplayEdgeToEdgePreference = true;
                im.SystemBarColor = ((ISolidColorBrush)U.B("Bg")).Color;
                ApplySafeArea(im.SafeAreaPadding);
                im.SafeAreaChanged += (_, a) => ApplySafeArea(a.SafeAreaPadding);
            }
            catch (Exception ex) { CrashReport.Warn("Системные отступы", ex); }
        }
        if (top.InputPane is { } ip) ip.StateChanged += (_, a) => OnKeyboard(a.NewState == Avalonia.Controls.Platform.InputPaneState.Open ? a.EndRect : default);
        Dispatcher.UIThread.Post(OnOpened, DispatcherPriority.Loaded);
    }

    void ApplySafeArea(Thickness t)
    {
        _safe = t;
        _bar.Padding = new Thickness(t.Left + 4, t.Top, t.Right + 4, 0);
        _host.Margin = new Thickness(t.Left, 0, t.Right, 0);
        Relayout();
    }

    void OnKeyboard(Rect occluded)
    {
        // клавиатура поверх нижней части: поднимаем страницу (поле ввода не прячется) и убираем вкладки
        double h = 0;
        if (occluded.Height > 0 && TopLevel.GetTopLevel(this) is { } top) h = Math.Max(0, top.Bounds.Height - occluded.Y);
        _keyboard = h;
        Relayout();
    }

    void Relayout()
    {
        bool focus = _stack.Count > 0 && _stack[^1] is IFocusPage { WantsFocus: true };
        bool tabs = !focus && _keyboard < 1;
        _tabs.IsVisible = tabs;
        _tabs.Padding = new Thickness(_safe.Left, 0, _safe.Right, _safe.Bottom);
        _frame.Margin = new Thickness(0, 0, 0, _keyboard > 0 ? _keyboard : tabs ? 0 : _safe.Bottom);
        _toast.Margin = new Thickness(16, 0, 16, 16);
    }

    void OnOpened()
    {
        TopLevel.GetTopLevel(this)?.RequestAnimationFrame(_ => Perf.WarmUpAfterFirstFrame());
        Select("home");
        Dispatcher.UIThread.Post(WordOfDay.Tick, DispatcherPriority.Background);
        if (!ProgressStore.P.Flags.Contains("onboarded")) Push(new OnboardingPage());
        // «Что нового» — о компьютерной версии; на телефоне всё новое, отмечаем как прочитанное
        else { WhatsNew.MarkSeen(); if (!Shell.TestRun) DispatcherTimer.RunOnce(() => WeekSummary.MaybeShow(), TimeSpan.FromSeconds(2)); }
        if (ProgressStore.LoadProblem is { } problem) DispatcherTimer.RunOnce(() => _ = Confirm(problem, "Понятно", "Закрыть"), TimeSpan.FromSeconds(1));
        if (ProgressStore.ShieldsUsedOnLoad > 0)
            DispatcherTimer.RunOnce(() => ShowToast(ProgressStore.ShieldsUsedOnLoad == 1 ? "Щит серии спас серию за пропущенный день!" : $"Щиты серии спасли серию за {ProgressStore.ShieldsUsedOnLoad} пропущенных дня!", "盾"), TimeSpan.FromSeconds(3));
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
        timer.Tick += (_, _) => { if (Challenges.RollDay(ProgressStore.P)) ProgressStore.Notify(); if (!Shell.TestRun) { Tray.Tick(); TgAuto.Tick(); } };
        timer.Start();
        UpdateStats();
        PhoneDebug.Run(this);
    }

    /// <summary>«Назад» системы. false — некуда (главная без открытых страниц): пусть телефон свернёт приложение.</summary>
    public bool HandleBack()
    {
        if (_overlay != null) { CloseOverlay(); return true; }
        if (_stack.Count > 1) { Pop(); return true; }
        if (_rootKey != "home") { NavigateRoot("home"); return true; }
        return false;
    }

    // ─────────── Верхняя строка ───────────
    Control BuildBar()
    {
        _back.Classes.Add("Ghost");
        _back.Width = 48; _back.Height = 48; _back.Padding = new Thickness(0);
        _back.HorizontalContentAlignment = HorizontalAlignment.Center; _back.VerticalContentAlignment = VerticalAlignment.Center;
        _back.Content = Art.Glyph("back", 22, U.B("Text"));
        _back.Click += (_, _) => Pop();
        Avalonia.Automation.AutomationProperties.SetName(_back, "Назад");

        _title.FontSize = 20; _title.FontWeight = FontWeight.SemiBold; _title.VerticalAlignment = VerticalAlignment.Center;
        _title.TextTrimming = TextTrimming.CharacterEllipsis; _title.MaxLines = 1;

        _streak.FontSize = 14; _streak.FontWeight = FontWeight.SemiBold; _streak.VerticalAlignment = VerticalAlignment.Center; _streak.Margin = new Thickness(4, 0, 0, 0);
        _flame = Art.Icon("flame", 22);
        var streakBtn = new Button { Classes = { "Ghost" }, Height = 40, Padding = new Thickness(10, 0), Content = new StackPanel { Orientation = Orientation.Horizontal, Children = { _flame, _streak } } };
        streakBtn.Click += (_, _) => Go("stats");
        Avalonia.Automation.AutomationProperties.SetName(streakBtn, "Серия и прогресс");
        var search = IconBtn("search", "Поиск", () => Push(new PhoneSearch()));
        _barRight.Children.Add(streakBtn);
        _barRight.Children.Add(search);

        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"), Height = 56 };
        g.Children.Add(_back);
        g.Children.Add(_title.Col(1));
        g.Children.Add(_barRight.Col(2));
        _bar.Child = g;
        _bar.Background = U.B("Bg");
        return _bar;
    }

    static Button IconBtn(string icon, string name, Action a)
    {
        var b = new Button { Classes = { "Ghost" }, Width = 48, Height = 48, Padding = new Thickness(0), HorizontalContentAlignment = HorizontalAlignment.Center, VerticalContentAlignment = VerticalAlignment.Center, Content = Art.Glyph(icon, 22, U.B("Muted")) };
        b.Click += (_, _) => a();
        Avalonia.Automation.AutomationProperties.SetName(b, name);
        return b;
    }

    // ─────────── Нижние вкладки ───────────
    Control BuildTabs()
    {
        var grid = new UniformGrid { Columns = Tabs.Length, Rows = 1, Height = 68 };
        _dueText.FontSize = 11; _dueText.FontWeight = FontWeight.Bold; _dueText.Foreground = U.B("OnAccent");
        _dueText.HorizontalAlignment = HorizontalAlignment.Center;
        _dueBadge.Background = U.B("Accent"); _dueBadge.CornerRadius = new CornerRadius(9); _dueBadge.MinWidth = 18; _dueBadge.Height = 18;
        _dueBadge.Padding = new Thickness(5, 0); _dueBadge.Child = _dueText; _dueBadge.IsVisible = false;
        _dueBadge.HorizontalAlignment = HorizontalAlignment.Center; _dueBadge.VerticalAlignment = VerticalAlignment.Top;
        _dueBadge.Margin = new Thickness(30, 4, 0, 0); _dueBadge.IsHitTestVisible = false;
        foreach (var t in Tabs)
        {
            var ink = new SolidColorBrush(((ISolidColorBrush)U.B("Muted")).Color);
            // выбранная вкладка — «таблетка» под значком, как в Material 3: видно издалека, где ты
            var pill = new Border { Width = 60, Height = 32, CornerRadius = new CornerRadius(16), Background = Brushes.Transparent, HorizontalAlignment = HorizontalAlignment.Center, Child = Art.MonoIcon(t.Icon, 26, ink).Center() };
            var label = new TextBlock { Text = t.Label, FontSize = 12, Foreground = ink, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 4, 0, 0) };
            var cell = new Grid { Background = Brushes.Transparent };
            cell.Children.Add(new StackPanel { VerticalAlignment = VerticalAlignment.Center, Children = { pill, label } });
            if (t.Key == "review") cell.Children.Add(_dueBadge);
            var key = t.Key;
            cell.Tapped += (_, _) => OnTab(key);
            Avalonia.Automation.AutomationProperties.SetName(cell, t.Label);
            _tabItems[key] = (pill, ink, label);
            grid.Children.Add(cell);
        }
        _tabs.Child = grid;
        _tabs.Background = U.B("Surface");
        _tabs.BorderBrush = U.B("Stroke");
        _tabs.BorderThickness = new Thickness(0, 1, 0, 0);
        return _tabs;
    }

    void OnTab(string key)
    {
        CloseOverlay();
        // повторное нажатие на открытую вкладку — к её началу (и наверх списка)
        if (_tabKey == key && _rootKey == key && _stack.Count == 1)
        {
            if (PageScroll(_stack[0]) is { } sv) sv.Offset = new Vector(sv.Offset.X, 0);
            return;
        }
        NavigateRoot(key);
    }

    void Select(string tab)
    {
        _tabKey = tab;
        foreach (var (k, (pill, ink, label)) in _tabItems)
        {
            bool on = k == tab;
            pill.Background = on ? U.B("AccentSoft") : Brushes.Transparent;
            ink.Color = ((ISolidColorBrush)U.B(on ? "Accent" : "Muted")).Color;
            label.Foreground = on ? U.B("Text") : ink;
            label.FontWeight = on ? FontWeight.SemiBold : FontWeight.Normal;
        }
    }

    // ─────────── Навигация ───────────
    public void NavigateRoot(string key)
    {
        if (!Factories.ContainsKey(key)) key = "home";
        Select(Tabs.Any(t => t.Key == key) ? key : "more");
        // «Повтор» пересоздаётся — очередь зависит от времени
        if (key == "review" || !_roots.TryGetValue(key, out var page))
        {
            page = Factories[key]();
            if (key != "review") _roots[key] = page;
        }
        // в памяти — последние 4 раздела: на телефоне память дороже, давно не открытый строится заново
        _rootOrder.Remove(key); _rootOrder.Add(key);
        while (_rootOrder.Count > 4) { _roots.Remove(_rootOrder[0]); _rootOrder.RemoveAt(0); }
        _rootKey = key;
        _stack.Clear();
        _scrollY.Clear();
        _stack.Add(page);
        Show(page, 0);
    }

    public void Go(string key) => NavigateRoot(key);

    public void Push(Control page)
    {
        PendingExpand = null;
        CloseOverlay();
        if (_stack.Count > 0 && PageScroll(_stack[^1]) is { } cur) _scrollY[_stack[^1]] = cur.Offset.Y;
        Resume.Remember(page);
        _stack.Add(page);
        Show(page, 1);
    }

    public void ExpandFrom(Control source, Control page) => Push(page);

    public void Pop()
    {
        if (_stack.Count <= 1) { if (_rootKey != "home") NavigateRoot("home"); return; }
        _scrollY.Remove(_stack[^1]);
        _stack.RemoveAt(_stack.Count - 1);
        Show(_stack[^1], -1);
        RestoreScroll(_stack[^1]);
    }

    static ScrollViewer? PageScroll(Control page) => page.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault();

    void RestoreScroll(Control page)
    {
        if (!_scrollY.Remove(page, out var y) || y < 1) return;
        int tries = 0;
        void Try()
        {
            if (_host.Content != page || PageScroll(page) is not { } sv) return;
            if (sv.Extent.Height - sv.Viewport.Height >= y || ++tries > 30) { sv.Offset = new Vector(sv.Offset.X, y); return; }
            Dispatcher.UIThread.Post(Try, DispatcherPriority.Background);
        }
        Dispatcher.UIThread.Post(Try, DispatcherPriority.Loaded);
    }

    void Show(Control page, int dir)
    {
        // фокус с поля ввода прежней страницы — иначе клавиатура остаётся висеть над новой
        TopLevel.GetTopLevel(this)?.FocusManager?.ClearFocus();
        _host.Content = null;
        _host.Content = page;
        bool sub = _stack.Count > 1;
        bool focus = page is IFocusPage { WantsFocus: true };
        _back.IsVisible = sub;
        _back.Content = Art.Glyph(focus ? "close" : "back", 22, U.B("Text"));
        _title.Margin = new Thickness(sub ? 0 : 14, 0, 8, 0);
        _title.Text = (page as IPage)?.Title ?? "Hibi";
        _title.FontSize = sub ? 18 : 22;
        _mini.OnPlayerPage = page is PlayerPage;
        _mini.Render();
        // в упражнении сверху ничего лишнего: только «закрыть» и название
        _barRight.IsVisible = !focus && !sub || page is PhoneMore;
        Relayout();
        (page as IPage)?.OnShown();
        // название раздела уже в верхней строке — в шапке страницы его не повторяем
        Dispatcher.UIThread.Post(() => HideDupTitle(page), DispatcherPriority.Loaded);
        if (Anim.Lite || dir == 0) { _host.Opacity = 1; _hostShift.X = 0; Anim.Stop((_host, "op")); Anim.Stop((_hostShift, "x")); }
        else
        {
            // короткий сдвиг вбок и проявление — только трансформация, без перерасчёта разметки
            Anim.Opacity(_host, 0.2, 1, 160);
            Anim.Run((_hostShift, "x"), dir > 0 ? 28 : -28, 0, 220, v => _hostShift.X = v, Ease.QuinticOut);
        }
        UpdateStats();
    }

    void HideDupTitle(Control page)
    {
        if (_host.Content != page) return;
        foreach (var tb in page.GetVisualDescendants().OfType<TextBlock>())
            if (tb.Tag as string == "hdr-title" && tb.Text == _title.Text) { tb.IsVisible = false; break; }
    }

    // ─────────── Сводка: серия и бейдж повторения ───────────
    public void UpdateStats()
    {
        Achievements.CheckNew();
        Challenges.Check();
        var p = ProgressStore.P;
        _streak.Text = p.Streak.ToString();
        if (_shownStreak >= 0 && p.Streak > _shownStreak && _flame != null) Anim.Flare(_flame);
        _shownStreak = p.Streak;
        int due = ProgressStore.DueCount();
        _dueBadge.IsVisible = due > 0;
        _dueText.Text = due > 99 ? "99+" : due.ToString();
    }

    public static string Plural(int n, string one, string few, string many)
    {
        n = Math.Abs(n) % 100;
        if (n is >= 11 and <= 14) return many;
        return (n % 10) switch { 1 => one, 2 or 3 or 4 => few, _ => many };
    }

    // ─────────── Тост ───────────
    Border BuildToast()
    {
        _toastJp.FontFamily = U.R<FontFamily>("JpSerif"); _toastJp.FontSize = 18; _toastJp.Foreground = U.B("Accent");
        _toastJp.VerticalAlignment = VerticalAlignment.Center; _toastJp.Margin = new Thickness(0, 0, 12, 0);
        _toastText.FontSize = 14; _toastText.VerticalAlignment = VerticalAlignment.Center; _toastText.TextWrapping = TextWrapping.Wrap;
        _toast.HorizontalAlignment = HorizontalAlignment.Stretch; _toast.VerticalAlignment = VerticalAlignment.Bottom;
        _toast.Background = U.B("Surface3"); _toast.BorderBrush = U.B("StrokeStrong"); _toast.BorderThickness = new Thickness(1);
        _toast.CornerRadius = new CornerRadius(14); _toast.Padding = new Thickness(16, 12); _toast.Opacity = 0; _toast.IsHitTestVisible = false;
        _toast.Child = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*"), Children = { _toastJp, _toastText.Col(1) } };
        return _toast;
    }

    public void ShowToast(string text, string? jp)
    {
        Dispatcher.UIThread.Post(Sfx.Notify, DispatcherPriority.Background);
        _toastText.Text = text;
        _toastJp.Text = jp ?? "";
        _toastJp.IsVisible = !string.IsNullOrEmpty(jp);
        Anim.Run((_toast, "op"), 0, 1, 3000, k => _toast.Opacity = k < 0.06 ? k / 0.06 : k < 0.87 ? 1 : (1 - k) / 0.13, Ease.Linear);
    }

    // ─────────── Лист снизу (слово дня, итоги, подсказки) ───────────
    public void ShowOverlay(Control content, double maxWidth = 620) => ShowSheet(content);

    public void ShowSheet(Control content, Action? closed = null)
    {
        CloseOverlay();
        var scrim = new Grid { Background = new SolidColorBrush(Color.FromArgb(0x99, 0, 0, 0)) };
        var handle = new Border { Width = 36, Height = 4, CornerRadius = new CornerRadius(2), Background = U.B("StrokeStrong"), HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 6) };
        var close = IconBtn("close", "Закрыть", CloseOverlay);
        close.HorizontalAlignment = HorizontalAlignment.Right; close.VerticalAlignment = VerticalAlignment.Top; close.Margin = new Thickness(0, 4, 4, 0);
        var body = new ScrollViewer { Content = content.M(20, 0, 20, 20 + _safe.Bottom), HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        var sheet = new Border
        {
            Background = U.B("Surface"), CornerRadius = new CornerRadius(24, 24, 0, 0), VerticalAlignment = VerticalAlignment.Bottom,
            MaxHeight = Math.Max(300, (Bounds.Height - _safe.Top) * 0.9), BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(0, 1, 0, 0),
            Child = new Grid { RowDefinitions = new RowDefinitions("Auto,*"), Children = { handle, close, body.RowAt(1) } },
        };
        // лист тянется вниз — закрыть (тот же жест, что у системных листов)
        double y0 = 0; bool drag = false;
        var shift = new TranslateTransform();
        sheet.RenderTransform = shift;
        sheet.PointerPressed += (_, e) => { if (e.GetPosition(sheet).Y < 40) { drag = true; y0 = e.GetPosition(scrim).Y; } };
        scrim.PointerMoved += (_, e) => { if (drag) shift.Y = Math.Max(0, e.GetPosition(scrim).Y - y0); };
        scrim.PointerReleased += (_, e) => { if (!drag) return; drag = false; if (shift.Y > 90) CloseOverlay(); else Anim.Run((shift, "y"), shift.Y, 0, 200, v => shift.Y = v, Ease.QuinticOut); };
        scrim.Children.Add(sheet);
        scrim.PointerPressed += (_, e) => { if (e.Source == scrim) CloseOverlay(); };
        _overlay = scrim;
        _overlayClosed = closed;
        _root.Children.Add(scrim);
        if (!Anim.Lite)
        {
            Anim.Opacity(scrim, 0, 1, 180);
            Anim.Run((shift, "y"), 260, 0, 300, v => shift.Y = v, Ease.QuinticOut);
        }
    }

    public void CloseOverlay()
    {
        if (_overlay == null) return;
        _root.Children.Remove(_overlay);
        _overlay = null;
        var c = _overlayClosed; _overlayClosed = null;
        c?.Invoke();
    }

    // ─────────── Вопрос «да/нет» ───────────
    public async Task<bool> Confirm(string text, string yes = "Да", string no = "Отмена") => await Choose(text, yes, no) == 0;

    /// <summary>Вопрос с несколькими ответами (первый — главный): номер выбранного или -1, если закрыли мимо или «Назад».</summary>
    public Task<int> Choose(string text, params string[] options)
    {
        var tcs = new TaskCompletionSource<int>();
        var scrim = new Grid { Background = new SolidColorBrush(Color.FromArgb(0x99, 0, 0, 0)) };
        void Done(int r) { _root.Children.Remove(scrim); tcs.TrySetResult(r); }
        var stack = U.Stack(U.T(text, "Body", 16).M(0, 0, 0, 12));
        for (int i = 0; i < options.Length; i++)
        {
            int idx = i;
            stack.Children.Add(U.Btn(options[i], () => Done(idx), i == 0 ? "Primary" : "")
                .Also(b => { b.Height = 48; b.HorizontalAlignment = HorizontalAlignment.Stretch; b.HorizontalContentAlignment = HorizontalAlignment.Center; b.Margin = new Thickness(0, 8, 0, 0); }));
        }
        var card = new Border
        {
            Classes = { "Card" }, MaxWidth = 420, Margin = new Thickness(24), HorizontalAlignment = HorizontalAlignment.Stretch, VerticalAlignment = VerticalAlignment.Center,
            Padding = new Thickness(22, 20),
            Child = stack,
        };
        scrim.Children.Add(card);
        scrim.PointerPressed += (_, e) => { if (e.Source == scrim) Done(-1); };
        _root.Children.Add(scrim);
        // «Назад» системы закрывает вопрос как «нет»
        var prev = _overlay; var prevClosed = _overlayClosed;
        _overlay = scrim; _overlayClosed = () => { tcs.TrySetResult(-1); _overlay = prev; _overlayClosed = prevClosed; };
        tcs.Task.ContinueWith(_ => Dispatcher.UIThread.Post(() => { if (_overlay == scrim) { _overlay = prev; _overlayClosed = prevClosed; } }));
        if (!Anim.Lite) Anim.FadeUp(card, 0, 10, 200);
        return tcs.Task;
    }

    // ─────────── То, что на телефоне выглядит иначе ───────────
    public void OpenPalette() => Push(new PhoneSearch());
    public void ToggleRail() { }
    public void ShowHotkeys() { }
    public void Quit() => Environment.Exit(0);

    public static void StartFocus(int minutes)
    {
        FocusTimer.Start(minutes);
        Shell.Toast($"Фокус {minutes} минут — потом перерыв", "集中");
    }
}
