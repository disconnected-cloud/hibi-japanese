using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Avalonia.VisualTree;
using RadioButton = Matsubakira.Compat.RadioButton;
using Matsubakira.Controls;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>«Мои тесты»: список своих наборов слов — создать, пройти, изменить, скопировать, удалить.</summary>
public sealed class MyTestsPage : UserControl, IPage
{
    public string Title => "Мои тесты";

    public void OnShown()
    {
        var root = new StackPanel { MaxWidth = 960 };
        var create = U.Btn("Новый тест", () => Shell.Open(new MyTestEditPage(MyTests.Create())), "Primary", "");
        root.Children.Add(U.Header("試", "Мои тесты", "Собери свой набор слов: вводи кандзи, кану или латиницу — чтение и перевод подставятся из словаря. Потом — карточки, выбор ответа или ввод.", create));

        var tests = MyTests.All;
        if (tests.Count == 0)
        {
            root.Children.Add(Art.Say("Здесь пока пусто. Создай тест — например, слова из любимой песни или к завтрашнему уроку: введи слово, а перевод я найду сама.", Mood.Wink, 130).M(0, 6, 0, 0));
            root.Children.Add(U.Btn("Создать первый тест", () => Shell.Open(new MyTestEditPage(MyTests.Create())), "Primary", "").Also(b => b.HorizontalAlignment = HorizontalAlignment.Left).M(0, 16, 0, 0));
        }
        foreach (var t in tests) root.Children.Add(Row(t).M(0, 0, 0, 10));
        Content = U.Page(root);
        Anim.Stagger(root, 40, 0, 12);
    }

    Control Row(UserTest t)
    {
        var g = U.Cols("auto", "*", "auto");
        g.Children.Add(Art.Icon("mytests", 44).CenterV());
        int n = t.Words.Count;
        var info = U.Stack(
            U.T(t.Name.Length > 0 ? t.Name : "Без названия", "H3", 16).Also(U.Preview),
            U.T($"{n} {MainView.Plural(n, "слово", "слова", "слов")} · {ShowLabel(t.Show).ToLowerInvariant()}", "Muted", 12.5).M(0, 2, 0, 0));
        if (n > 0)
            info.Children.Add(new TextBlock
            {
                Text = string.Join("  ·  ", t.Words.Take(8).Select(w => MyTests.Front(w, t.Show))), FontFamily = U.R<FontFamily>("JpFont"), FontSize = 14,
                Foreground = U.B("Faint"), Margin = new Thickness(0, 4, 0, 0),
            }.Also(U.Preview));
        g.Children.Add(info.CenterV().M(14, 0, 12, 0).Col(1));

        var play = U.Btn("Пройти", () => MyTestRun.Start(t), "Primary", "");
        play.IsEnabled = n > 0;
        var edit = U.Btn("Изменить", () => Shell.Open(new MyTestEditPage(t)), "", "");
        var copy = new Button { Content = "", Width = 36, Height = 36, Classes = { "IconButton" } }.Tip("Дублировать");
        copy.Click += (_, _) => { var c = MyTests.Duplicate(t); Shell.Toast($"Создана копия «{c.Name}»", "写"); OnShown(); };
        var del = new Button { Content = "", Width = 36, Height = 36, Classes = { "IconButton" } }.Tip("Удалить");
        del.Click += async (_, _) =>
        {
            if (!await Shell.Confirm($"Удалить тест «{t.Name}»? Слова в твоих карточках останутся.", "Удалить")) return;
            MyTests.Delete(t);
            OnShown();
        };
        g.Children.Add(U.Row(8, play, edit, copy, del).CenterV().Col(2));
        var card = new Border { Classes = { "Card" }, Padding = new Thickness(16, 14), Child = g, Cursor = Cursors.Hand };
        card.PointerReleased += (_, e) =>
        {
            if (e.InitialPressMouseButton == MouseButton.Left && e.Source is Visual v && v.FindAncestorOfType<Button>(true) == null) Shell.Open(new MyTestEditPage(t));
        };
        return card;
    }

    public static string ShowLabel(string show) => show switch { "kana" => "Хирагана", "ruby" => "Кандзи с фуриганой", _ => "Кандзи" };
}

/// <summary>
/// Редактор своего теста: поле ввода ищет слово в словаре (кандзи, кана, ромадзи или по-русски) и подставляет
/// написание, чтение и перевод; несколько вариантов — список на выбор. Перевод правится прямо в строке.
/// </summary>
public sealed class MyTestEditPage : UserControl, IPage
{
    public string Title => "Мой тест";
    readonly UserTest _t;

    // поля живут между перестройками страницы — сохраняют текст, курсор и фокус
    readonly TextBox _input = new TextBox { FontSize = 18, Padding = new Thickness(44, 10, 16, 10), VerticalContentAlignment = VerticalAlignment.Center }.AnswerBox();
    readonly TextBox _paste = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 120, MaxHeight = 260, FontSize = 15 };
    readonly TextBox _name = new() { FontSize = 18, FontWeight = FontWeight.SemiBold };
    readonly StackPanel _cands = new() { Margin = new Thickness(0, 8, 0, 0) };
    readonly StackPanel _list = new();
    readonly TextBlock _status = U.T("", "Muted", 12.5);
    readonly TextBlock _listHead = U.T("", "Overline");
    readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(180) };
    List<TestCandidate> _found = new();
    string _foundFor = "";
    int _pick, _searchId;
    bool _pasteOpen;

    public MyTestEditPage(UserTest t)
    {
        _t = t;
        _input.Watermark = "猫, ねこ, neko или «кошка» — перевод найдётся сам";
        _paste.FontFamily = U.R<FontFamily>("JpFont");
        _paste.Watermark = "По слову в строке. Перевод можно указать сразу: 猫 — кошка";
        _name.Text = t.Name;
        _name.LostFocus += (_, _) => Rename();
        _name.KeyDown += (_, e) => { if (e.Key == Key.Enter) { e.Handled = true; Rename(); _input.Focus(); } };
        _debounce.Tick += (_, _) => { _debounce.Stop(); _ = Lookup(); };
        _input.TextChanged += (_, _) => { _debounce.Stop(); _debounce.Start(); };
        // Enter, ↑ и ↓ — раньше, чем их обработает само поле
        _input.AddHandler(KeyDownEvent, (_, e) =>
        {
            if (e.Key == Key.Enter) { e.Handled = true; _ = AddTyped(); }
            else if (e.Key is Key.Down or Key.Up && _found.Count > 0)
            {
                e.Handled = true;
                _pick = (_pick + (e.Key == Key.Down ? 1 : _found.Count - 1)) % _found.Count;
                ShowCands();
            }
            else if (e.Key == Key.Escape && (_input.Text ?? "").Length > 0) { e.Handled = true; _input.Text = ""; }
        }, RoutingStrategies.Tunnel);
    }

    public async void OnShown()
    {
        Build();
        Dispatcher.UIThread.Post(() => _input.Focus(), DispatcherPriority.Input);
        if (!JDict.Loaded)
        {
            _status.Text = "Загружаю словарь…";
            try { await JDict.LoadAsync(); _status.Text = ""; await Lookup(); } // успели ввести слово, пока грузился словарь
            catch { _status.Text = "Словарь не загрузился — слова добавятся как есть, перевод допиши сам."; }
        }
    }

#if DEBUG
    /// <summary>Отладка: слово в поле ввода — для снимка списка вариантов.</summary>
    public void DebugType(string s) => _input.Text = s;
#endif

    void Rename()
    {
        var name = (_name.Text ?? "").Trim();
        if (name.Length == 0) { _name.Text = _t.Name; return; }
        if (name == _t.Name) return;
        _t.Name = name;
        MyTests.Touch(_t);
        Build();
    }

    void Build()
    {
        var root = new StackPanel { MaxWidth = 960 };
        var start = U.Btn("Пройти тест", () => { Rename(); MyTestRun.Start(_t); }, "Primary", "");
        start.IsEnabled = _t.Words.Count > 0;
        int n = _t.Words.Count;
        root.Children.Add(U.Header("試", _t.Name.Length > 0 ? _t.Name : "Без названия",
            n == 0 ? "Добавь слова: введи слово и нажми Enter — чтение и перевод подставятся из словаря." : $"{n} {MainView.Plural(n, "слово", "слова", "слов")} · перевод можно поправить прямо в списке", start));

        // Название, вид и режим
        var opts = new StackPanel();
        var nameRow = U.Cols("120", "*");
        nameRow.Children.Add(U.T("Название", "Body", 14).CenterV());
        nameRow.Children.Add(_name.Detach().Col(1));
        opts.Children.Add(nameRow);
        opts.Children.Add(ChipRow("Показывать", "show", new[] { ("kanji", "Кандзи"), ("kana", "Хирагана"), ("ruby", "Кандзи с фуриганой") }, _t.Show,
            v => { _t.Show = v; MyTests.Touch(_t); RebuildList(); }).M(0, 12, 0, 0));
        opts.Children.Add(ChipRow("Режим", "mode", new[] { ("cards", "Карточки"), ("choice", "Выбор перевода"), ("type", "Ввод ответа") }, _t.Mode,
            v => { _t.Mode = v; ProgressStore.Notify(); }).M(0, 8, 0, 0));
        opts.Children.Add(ChipRow("Направление", "dir", new[] { ("jr", "Японский → русский"), ("rj", "Русский → японский") }, _t.Reverse ? "rj" : "jr",
            v => { _t.Reverse = v == "rj"; ProgressStore.Notify(); }).M(0, 8, 0, 0));
        opts.Children.Add(U.T("Слова без кандзи всегда показываются каной. Строка латиницы — как в настройках («Показывать ромадзи»).", "Muted", 12).Also(x => x.TextWrapping = TextWrapping.Wrap).M(120, 6, 0, 0));
        root.Children.Add(U.Card(opts, new Thickness(22, 18, 22, 16)));

        // Добавление слов
        var add = new StackPanel();
        add.Children.Add(U.T("ДОБАВИТЬ СЛОВО", "Overline").M(0, 0, 0, 8));
        var box = new Grid();
        box.Children.Add(_input.Detach());
        box.Children.Add(new TextBlock { Text = "", FontFamily = U.R<FontFamily>("Icons"), FontSize = 16, Foreground = U.B("Muted"), Margin = new Thickness(16, 0, 0, 0), IsHitTestVisible = false, VerticalAlignment = VerticalAlignment.Center });
        var addBtn = U.Btn("Добавить", () => _ = AddTyped(), "Primary", "");
        var boxRow = U.Cols("*", "auto");
        boxRow.Children.Add(box);
        boxRow.Children.Add(addBtn.M(10, 0, 0, 0).Col(1));
        add.Children.Add(boxRow);
        add.Children.Add(_cands.Detach());
        var foot = U.Cols("*", "auto");
        foot.Children.Add(_status.Detach().Also(x => x.TextWrapping = TextWrapping.Wrap).CenterV());
        foot.Children.Add(U.Btn(_pasteOpen ? "Скрыть список" : "Вставить список", () => { _pasteOpen = !_pasteOpen; Build(); if (_pasteOpen) _paste.Focus(); }, "Ghost", "").Col(1));
        add.Children.Add(foot.M(0, 8, 0, 0));
        if (_pasteOpen)
        {
            add.Children.Add(_paste.Detach().M(0, 8, 0, 0));
            add.Children.Add(U.Row(8,
                U.Btn("Добавить все строки", AddPasted, "Primary", ""),
                U.Btn("Вставить из буфера", async () =>
                {
                    if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clip) return;
                    var text = await clip.GetTextAsync();
                    if (string.IsNullOrWhiteSpace(text)) { Shell.Toast("В буфере нет текста", "!"); return; }
                    _paste.Text = text;
                }, "")).M(0, 10, 0, 0));
        }
        root.Children.Add(U.Card(add, new Thickness(22, 18, 22, 16)).M(0, 14, 0, 0));

        // Список слов
        var words = new StackPanel();
        var head = U.Cols("*", "auto");
        head.Children.Add(_listHead.Detach().CenterV());
        var toCards = U.Btn("Все — в мои карточки", () =>
        {
            int added = MyTests.AddToCards(_t);
            Shell.Toast(added == 0 ? "Все слова теста уже в твоих карточках" : $"{added} {MainView.Plural(added, "слово добавлено", "слова добавлены", "слов добавлено")} в карточки — придут на повторение", "語");
        }, "Ghost", "").Tip("Слова попадут в повторения по расписанию (раздел «Слова» → «Мои слова»)");
        toCards.IsEnabled = n > 0;
        head.Children.Add(toCards.Col(1));
        words.Children.Add(head);
        words.Children.Add(_list.Detach().M(0, 6, 0, 0));
        root.Children.Add(U.Card(words, new Thickness(22, 16, 22, 14)).M(0, 14, 0, 0));
        RebuildList();
        ShowCands();
        Content = U.Page(root);
    }

    static Control ChipRow(string label, string group, (string key, string text)[] items, string current, Action<string> set)
    {
        var g = U.Cols("120", "*");
        g.Children.Add(U.T(label, "Body", 14).CenterV());
        var wrap = new WrapPanel();
        foreach (var (key, text) in items)
        {
            var rb = new RadioButton { Classes = { "ChipRadio" }, Content = text, GroupName = "mt-" + group, IsChecked = key == current, Margin = new Thickness(0, 0, 8, 0) };
            var k = key;
            rb.Checked += (_, _) => set(k);
            wrap.Children.Add(rb);
        }
        g.Children.Add(wrap.Col(1));
        return g;
    }

    // ─────────── Поиск и добавление ───────────

    async Task Lookup()
    {
        int id = ++_searchId;
        var q = (_input.Text ?? "").Trim();
        if (q.Length == 0 || !JDict.Loaded) { _found = new(); _foundFor = q; _pick = 0; ShowCands(); return; }
        var res = await Task.Run(() => MyTests.Candidates(q));
        if (id != _searchId) return; // пришёл более новый запрос
        _found = res; _foundFor = q; _pick = 0;
        ShowCands();
    }

    void ShowCands()
    {
        _cands.Children.Clear();
        var q = (_input.Text ?? "").Trim();
        if (q.Length == 0 || _foundFor != q) return;
        if (_found.Count == 0)
        {
            _cands.Children.Add(U.T(q.Any(c => c is >= 'а' and <= 'я' or >= 'А' and <= 'Я')
                ? "В словаре не нашлось. Попробуй другое слово или введи по-японски."
                : "В словаре не нашлось — Enter добавит слово как есть, перевод допишешь в списке.", "Muted", 13).M(2, 0, 0, 0));
            return;
        }
        for (int i = 0; i < _found.Count; i++) _cands.Children.Add(CandRow(_found[i], i));
        _cands.Children.Add(U.T("Enter — добавить выделенное · ↑ ↓ — выбрать · можно нажать на вариант", "Muted", 12).M(2, 4, 0, 0).Also(x => x.Foreground = U.B("Faint")));
    }

    Control CandRow(TestCandidate c, int i)
    {
        var g = U.Cols("190", "*", "auto");
        bool kanji = c.Jp != c.Kana;
        g.Children.Add(U.Stack(U.Jp(c.Jp, 19).Also(U.Preview),
            U.T(kanji ? $"{c.Kana} · {Kana.ToRomaji(c.Kana)}" : Kana.ToRomaji(c.Kana), "Muted", 12).Also(U.Preview)).CenterV());
        g.Children.Add(U.T(c.Ru, "Body", 13.5).Also(x => { x.TextWrapping = TextWrapping.Wrap; x.MaxHeight = 40; x.TextTrimming = TextTrimming.CharacterEllipsis; }).CenterV().M(8, 0, 8, 0).Col(1));
        var pills = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center };
        if (_t.Words.Any(w => w.Key == c.ToWord().Key)) pills.Children.Add(U.Pill("уже в тесте", U.B("Surface2"), U.B("Muted")));
        if (c.Course) pills.Children.Add(U.Pill("из курса", U.B("GoodSoft"), U.B("Good")));
        else if (c.Common) pills.Children.Add(U.Pill("частое", U.B("Surface2"), U.B("Muted")));
        if (c.Eng) pills.Children.Add(U.Pill("англ.", U.B("AccentSoft"), U.B("Accent")).Tip("Русского перевода в словаре нет — показан английский. Поправь в списке."));
        g.Children.Add(pills.Col(2));
        bool sel = i == _pick;
        var bd = new Border
        {
            Child = g, Padding = new Thickness(12, 6), Margin = new Thickness(0, 0, 0, 4), CornerRadius = new CornerRadius(10), BorderThickness = new Thickness(1),
            Background = sel ? U.B("Surface2") : Brushes.Transparent, BorderBrush = sel ? U.B("Accent") : U.B("Stroke"),
        };
        bd.OnClick(() => Add(c.ToWord()));
        return bd;
    }

    async Task AddTyped()
    {
        var q = (_input.Text ?? "").Trim();
        if (q.Length == 0) return;
        if (_foundFor != q && JDict.Loaded) { _debounce.Stop(); await Lookup(); }
        if (_found.Count > 0 && _foundFor == q) { Add(_found[Math.Clamp(_pick, 0, _found.Count - 1)].ToWord()); return; }
        if (q.Any(c => c is >= 'а' and <= 'я' or >= 'А' and <= 'Я')) { _status.Text = "По-русски слово ищется только в словаре — введи его по-японски или латиницей."; return; }
        Add(MyTests.Raw(q));
    }

    void Add(TestWord w)
    {
        if (!MyTests.Add(_t, w)) { _status.Text = $"«{w.Jp}» уже есть в тесте"; Anim.Shake(_input); return; }
        _status.Text = $"Добавлено: {w.Jp}" + (w.Ru.Length > 0 ? $" — {w.Ru}" : " — допиши перевод в списке");
        _input.Text = "";
        _found = new(); _foundFor = ""; _pick = 0;
        ShowCands();
        if (_t.Words.Count == 1) { Build(); Dispatcher.UIThread.Post(() => _input.Focus(), DispatcherPriority.Input); return; } // первое слово — включить кнопки
        RebuildList();
        if (_list.Children.Count > 0) { Anim.FadeUp(_list.Children[^1], 0, 10, 260); _list.Children[^1].BringIntoView(); }
        _input.Focus();
    }

    void AddPasted()
    {
        var text = _paste.Text ?? "";
        if (text.Trim().Length == 0) return;
        if (!JDict.Loaded) { Shell.Toast("Словарь ещё загружается — подожди пару секунд", "…"); return; }
        int before = _t.Words.Count;
        int n = MyTests.AddLines(_t, text);
        int lines = text.Split('\n').Count(l => l.Trim().Length > 0);
        _status.Text = n == 0 ? "Новых слов не нашлось — все уже в тесте или их нет в словаре"
            : $"Добавлено {n} {MainView.Plural(n, "слово", "слова", "слов")}" + (lines > n ? $" · пропущено строк: {lines - n} (повторы или нет в словаре)" : "");
        if (n > 0) { _paste.Text = ""; _pasteOpen = false; }
        Build();
        if (before == 0 && n > 0) Anim.Stagger(_list, 25, 0, 20);
    }

    // ─────────── Список слов ───────────

    void RebuildList()
    {
        _list.Children.Clear();
        int n = _t.Words.Count;
        _listHead.Text = n == 0 ? "СЛОВА" : $"СЛОВА · {n}";
        if (n == 0)
        {
            _list.Children.Add(U.T("Пока пусто. Введи слово выше и нажми Enter — или вставь готовый список.", "Muted", 13).M(0, 6, 0, 4));
            return;
        }
        for (int i = 0; i < n; i++) _list.Children.Add(WordRow(_t.Words[i], i));
    }

    Control WordRow(TestWord w, int i)
    {
        var g = U.Cols("34", "220", "*", "auto");
        g.Children.Add(U.T((i + 1).ToString(), "Muted", 13).CenterV());
        var face = U.Stack(MyTestRun.Face(w, _t.Show, 22).Also(f => f.HorizontalAlignment = HorizontalAlignment.Left));
        // строка под словом: чтение, если его не видно, и латиница по настройке
        var sub = new List<string>();
        if (_t.Show == "kanji" && w.HasKanji) sub.Add(w.Kana);
        if (ProgressStore.P.ShowRomaji) sub.Add(w.Romaji);
        if (sub.Count > 0) face.Children.Add(U.T(string.Join(" · ", sub), "Muted", 12).Also(U.Preview));
        g.Children.Add(face.CenterV().M(0, 0, 12, 0).Col(1));

        var ru = new TextBox { Text = w.Ru, FontSize = 14, Watermark = "перевод…", VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        if (w.Ru.Length == 0) ru.BorderBrush = U.B("Gold");
        ru.TextChanged += (_, _) =>
        {
            var v = (ru.Text ?? "").Trim();
            if (v == w.Ru) return;
            w.Ru = v;
            ru.ClearValue(TextBox.BorderBrushProperty);
            MyTests.Touch(_t);
        };
        g.Children.Add(ru.Col(2));

        var up = IconBtn("", "Выше", 90, () => Move(i, -1));
        up.IsEnabled = i > 0;
        var down = IconBtn("", "Ниже", 90, () => Move(i, 1));
        down.IsEnabled = i < _t.Words.Count - 1;
        var del = IconBtn("", "Убрать из теста", 0, () =>
        {
            _t.Words.Remove(w);
            MyTests.Touch(_t);
            _status.Text = $"Убрано: {w.Jp}";
            if (_t.Words.Count == 0) Build(); else RebuildList();
        });
        g.Children.Add(U.Row(2, U.SpeakBtnSmall(w.Kana.Length > 0 ? w.Kana : w.Jp), up, down, del).CenterV().M(10, 0, 0, 0).Col(3));
        return new Border { BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(0, i == 0 ? 0 : 1, 0, 0), Padding = new Thickness(0, 7), Child = g };
    }

    static Button IconBtn(string glyph, string tip, double angle, Action click)
    {
        var b = new Button
        {
            Width = 30, Height = 30, Classes = { "IconButton" }, VerticalAlignment = VerticalAlignment.Center,
            Content = new TextBlock { Text = glyph, FontFamily = U.R<FontFamily>("Icons"), FontSize = 13, RenderTransform = new RotateTransform(angle), RenderTransformOrigin = RelativePoint.Center },
        }.Tip(tip);
        b.Click += (_, _) => click();
        return b;
    }

    void Move(int i, int d)
    {
        int j = i + d;
        if (j < 0 || j >= _t.Words.Count) return;
        (_t.Words[i], _t.Words[j]) = (_t.Words[j], _t.Words[i]);
        MyTests.Touch(_t);
        RebuildList();
    }
}
