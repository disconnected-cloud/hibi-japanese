using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Matsubakira.Controls;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>
/// Прохождение своего теста: карточки («знаю / не знаю»), выбор из четырёх вариантов или ввод ответа,
/// японский → русский или наоборот. Ошибки возвращаются в конце; на итогах — список ошибок и «Повторить ошибки».
/// </summary>
public sealed class MyTestRun : Grid, IPage, IKeyTarget, IFocusPage
{
    public string Title { get; }
    readonly UserTest _t;
    readonly string _mode;
    readonly bool _rev;
    List<TestWord> _set;                     // слова этого захода (весь тест или только ошибки)
    List<TestWord> _queue = new();
    readonly HashSet<TestWord> _wrong = new();
    int _idx, _xp, _correct;
    bool _locked, _flipped;
    TestWord W => _queue[_idx];

    readonly Grid _main = new();
    readonly ProgressBar _bar = new() { Height = 10, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _count = new() { FontSize = 13, Foreground = U.B("Muted"), VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0) };
    readonly Border _card;
    readonly ContentControl _face = new();
    readonly Panel _answers = new Grid { MaxWidth = 760 };
    readonly UniformGrid _options = new() { Columns = 2, MaxWidth = 760 };
    readonly TextBox _input = new TextBox { MaxWidth = 520, TextAlignment = TextAlignment.Center, FontSize = 18 }.AnswerBox();
    readonly Grid _typePanel = new() { MaxWidth = 520 };
    readonly Border _feedback;
    readonly TextBlock _fbIcon = new() { FontFamily = U.R<FontFamily>("Icons"), FontSize = 22, VerticalAlignment = VerticalAlignment.Center };
    readonly TextBlock _fbTitle = new() { FontSize = 16, FontWeight = FontWeight.Bold, TextWrapping = TextWrapping.Wrap };
    readonly TextBlock _fbText = new() { FontSize = 14, TextWrapping = TextWrapping.Wrap, Foreground = U.B("Text") };
    readonly DispatcherTimer _auto = new() { Interval = TimeSpan.FromMilliseconds(900) };

    /// <summary>Открыть тест в последнем выбранном режиме. Слова без перевода пропускаются — их не с чем сверить.</summary>
    public static void Start(UserTest t)
    {
        var words = t.Words.Where(w => w.Ru.Length > 0).ToList();
        if (words.Count == 0) { Shell.Toast(t.Words.Count == 0 ? "В тесте пока нет слов" : "Допиши переводы — без них нечего проверять", "!"); return; }
        if (words.Count < t.Words.Count) Shell.Toast($"Без перевода пропущено: {t.Words.Count - words.Count}", "!");
        Shell.Open(new MyTestRun(t, t.Mode, t.Reverse, words));
    }

    public MyTestRun(UserTest t, string mode, bool reverse, List<TestWord> words)
    {
        _t = t; _mode = mode; _rev = reverse; _set = words;
        Title = t.Name.Length > 0 ? t.Name : "Мой тест";
        Margin = new Thickness(40, 8, 40, 28);
        _auto.Tick += (_, _) => { _auto.Stop(); if (TopLevel.GetTopLevel(this) != null) Next(); };

        _main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _main.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        _main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        _main.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto, MinHeight = 96 }); // место под отзыв

        var top = U.Cols("*", "auto", "auto");
        top.Margin = new Thickness(0, 0, 0, 12);
        top.Children.Add(_bar);
        top.Children.Add(_count.Col(1));
        top.Children.Add(U.Pill(ModeLabel(mode) + " · " + (reverse ? "рус → яп" : "яп → рус")).CenterV().M(12, 0, 0, 0).Col(2));
        _main.Children.Add(top);

        var speak = U.SpeakBtn(() => SpeakOf(W));
        speak.HorizontalAlignment = HorizontalAlignment.Right; speak.VerticalAlignment = VerticalAlignment.Top;
        var cardGrid = new Grid();
        cardGrid.Children.Add(_face);
        cardGrid.Children.Add(speak);
        _card = new Border
        {
            Classes = { "Card" }, Child = cardGrid, MaxWidth = 760, MinHeight = mode == "cards" ? 340 : 240, Padding = new Thickness(28), Margin = new Thickness(0, 8, 0, 20),
            BoxShadow = mode == "cards" ? BoxShadows.Parse("0 6 24 0 #59000000") : default,
        };
        if (mode == "cards") { _card.Cursor = Cursors.Hand; _card.OnClick(() => { if (!_flipped) Flip(); }); }
        _main.Children.Add(_card.RowAt(1));

        var check = U.Btn("Проверить", CheckTyped, "Primary");
        check.HorizontalAlignment = HorizontalAlignment.Right; check.Margin = new Thickness(0, 6, 6, 6);
        _input.Padding = new Thickness(16, 12, 140, 12);
        _input.Watermark = reverse ? "Каной или латиницей: ねこ / neko" : "Перевод по-русски";
        _typePanel.Children.Add(_input);
        _typePanel.Children.Add(check);
        _answers.Children.Add(_options);
        _answers.Children.Add(_typePanel);
        _main.Children.Add(_answers.RowAt(2));

        var next = U.Btn("Далее", Next, "Primary", "");
        var fbGrid = U.Cols("auto", "*", "auto");
        fbGrid.Children.Add(_fbIcon);
        fbGrid.Children.Add(U.Stack(_fbTitle, _fbText).CenterV().M(14, 0, 14, 0).Col(1));
        fbGrid.Children.Add(next.CenterV().Col(2));
        _feedback = new Border { CornerRadius = new CornerRadius(16), Padding = new Thickness(20, 12, 14, 12), Child = fbGrid, MaxWidth = 760, Margin = new Thickness(0, 16, 0, 0), VerticalAlignment = VerticalAlignment.Top, Opacity = 0, BorderThickness = new Thickness(1) };
        _main.Children.Add(_feedback.RowAt(3));

        Begin(words);
    }

    public static string ModeLabel(string mode) => mode switch { "choice" => "Выбор перевода", "type" => "Ввод ответа", _ => "Карточки" };

    static string SpeakOf(TestWord w) => w.Kana.Length > 0 ? w.Kana : w.Jp;

    /// <summary>Слово в выбранном виде: кандзи, кана или кандзи с фуриганой (у слов без кандзи — всегда кана).</summary>
    public static Control Face(TestWord w, string show, double size, IBrush? fg = null) =>
        show == "ruby" && w.HasKanji && w.Kana.Length > 0 ? U.Ruby(w.Jp, w.Kana, size, fg) : U.Jp(MyTests.Front(w, show), size, fg);

    /// <summary>Чтение уже видно фуриганой над словом (U.Ruby помечает такую панель) — отдельной строкой каны не повторяем.</summary>
    static bool HasFurigana(Control face) => face is Panel { Tag: "ruby" };

    void Begin(List<TestWord> words)
    {
        _set = words;
        _queue = words.Shuffled();
        _wrong.Clear();
        _idx = _xp = _correct = 0;
        Children.Clear();
        Children.Add(_main);
        Render();
    }

    // ─────────── Вопрос ───────────

    void Render()
    {
        _locked = _flipped = false;
        _auto.Stop();
        _bar.Maximum = _queue.Count; _bar.Value = _idx;
        _count.Text = $"{_idx + 1} / {_queue.Count}";
        Anim.Opacity(_feedback, _feedback.Opacity, 0, 120);
        _feedback.IsHitTestVisible = false;
        _face.Content = Prompt(W);
        Anim.FadeUp(_card, 0, 10, 300);

        _options.IsVisible = _typePanel.IsVisible = false;
        if (_mode == "cards") CardButtons(false);
        else if (_mode == "type")
        {
            _typePanel.IsVisible = true;
            _input.Text = ""; _input.IsEnabled = true;
            Dispatcher.UIThread.Post(() => _input.Focus(), DispatcherPriority.Input);
        }
        else
        {
            _options.IsVisible = true;
            _options.Children.Clear();
            int n = 1;
            foreach (var o in MyTests.Options(_t, W, _rev)) _options.Children.Add(OptionButton(n++, o));
            Anim.Stagger(_options, 35, 60);
            Focus();
        }
        if (!_rev && _mode != "type" && ProgressStore.AutoSpeakOn && _t.Show != "kanji") Speech.Say(SpeakOf(W)); // кандзи без подсказки на слух
    }

    /// <summary>Лицевая сторона: японское слово в виде теста или русский перевод.</summary>
    Control Prompt(TestWord w)
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        if (_rev)
        {
            sp.Children.Add(U.T(w.Ru, "H1", w.Ru.Length > 30 ? 24 : 32).Also(t => { t.TextWrapping = TextWrapping.Wrap; t.MaxWidth = 640; }).Center());
            sp.Children.Add(U.T(_mode == "type" ? "Напиши по-японски: каной, латиницей или кандзи" : _mode == "choice" ? "Выбери японское слово" : "Вспомни японское слово", "Muted", 14).Center().M(0, 12, 0, 0));
        }
        else
        {
            double size = MyTests.Front(w, _t.Show).Length > 5 ? 52 : 76;
            sp.Children.Add(Face(w, _t.Show, size).Also(f => f.HorizontalAlignment = HorizontalAlignment.Center));
            // латиница — только если чтение и так видно (кана или фуригана): иначе тест кандзи превратился бы в подсказку
            if (ProgressStore.P.ShowRomaji && (_t.Show != "kanji" || !w.HasKanji)) sp.Children.Add(U.T(w.Romaji, "Muted", 15).Center().M(0, 8, 0, 0));
            if (_mode == "type") sp.Children.Add(U.T("Напиши перевод", "Muted", 14).Center().M(0, 12, 0, 0));
        }
        var g = new Grid();
        g.Children.Add(sp);
        if (_mode == "cards" && !_flipped)
            g.Children.Add(U.T("Нажми на карточку или пробел", "Muted", 12).Also(t => { t.Foreground = U.B("Faint"); t.VerticalAlignment = VerticalAlignment.Bottom; }).Center());
        return g;
    }

    /// <summary>Обратная сторона карточки и разбор после ответа: написание, чтение, латиница, перевод.</summary>
    Control Answer(TestWord w)
    {
        var sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var face = Face(w, _t.Show == "kana" ? "kana" : "ruby", MyTests.Front(w, _t.Show).Length > 5 ? 44 : 60).Also(f => f.HorizontalAlignment = HorizontalAlignment.Center);
        sp.Children.Add(face);
        if (_t.Show != "kana" && w.HasKanji && !HasFurigana(face)) sp.Children.Add(U.Jp(w.Kana, 20, U.B("Accent")).Center().M(0, 6, 0, 0));
        if (ProgressStore.P.ShowRomaji) sp.Children.Add(U.T(w.Romaji, "Muted", 14).Center().M(0, 2, 0, 0));
        sp.Children.Add(new Border { Height = 1, Background = U.B("Stroke"), Margin = new Thickness(60, 16, 60, 14) });
        sp.Children.Add(U.T(w.Ru, "H2", 24).Also(t => { t.TextWrapping = TextWrapping.Wrap; t.MaxWidth = 640; }).Center());
        return sp;
    }

    // ─────────── Карточки ───────────

    void CardButtons(bool flipped)
    {
        _answers.Children.Remove(_cardBar);
        _cardBar = U.Cols("*", "16", "*");
        _cardBar.MaxWidth = 560;
        if (!flipped)
        {
            var show = U.Btn("Показать ответ · пробел", Flip, "Primary");
            show.HorizontalAlignment = HorizontalAlignment.Center; show.MinWidth = 280; show.Padding = new Thickness(24, 14);
            _cardBar.Children.Add(show.Col(0, 3));
        }
        else
        {
            _cardBar.Children.Add(Rate("Не знаю", "1 · ←", "Bad", false).Col(0));
            _cardBar.Children.Add(Rate("Знаю", "2 · →", "Good", true).Col(2));
            Anim.Stagger(_cardBar, 30, 80);
        }
        _answers.Children.Add(_cardBar);
    }
    Grid _cardBar = new();

    Button Rate(string label, string keys, string brush, bool ok)
    {
        var b = new Button
        {
            Content = U.Stack(U.T(label, "H3", 16, U.B(brush)).Center(), U.T(keys, "Muted", 12).Center().M(0, 3, 0, 0)),
            Padding = new Thickness(10, 12), HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        b.Click += (_, _) => Known(ok);
        return b;
    }

    void Flip()
    {
        if (_flipped || _mode != "cards") return;
        _flipped = true;
        var w = W;
        Anim.Flip(_card, () => _face.Content = Answer(w));
        if (ProgressStore.AutoSpeakOn) Speech.Say(SpeakOf(w));
        CardButtons(true);
    }

    void Known(bool ok)
    {
        if (!_flipped || _locked) return;
        _locked = true;
        Result(ok);
        Next();
    }

    // ─────────── Выбор и ввод ───────────

    Button OptionButton(int n, TestWord o)
    {
        var g = new Grid();
        g.Children.Add(new Border
        {
            Width = 26, Height = 26, CornerRadius = new CornerRadius(8), Background = U.B("Surface2"), HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(14, 0, 0, 0),
            Child = new TextBlock { Text = n.ToString(), FontSize = 12, Foreground = U.B("Muted"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center },
        });
        Control text = _rev
            ? Face(o, _t.Show, 24).Also(f => f.HorizontalAlignment = HorizontalAlignment.Center)
            : new TextBlock { Text = o.Ru, FontSize = 18, TextWrapping = TextWrapping.Wrap, TextAlignment = TextAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, MaxHeight = 52, TextTrimming = TextTrimming.CharacterEllipsis };
        text.VerticalAlignment = VerticalAlignment.Center;
        text.Margin = new Thickness(48, 8, 48, 8);
        g.Children.Add(text);
        // варианты с фуриганой выше обычных — все кнопки одной высоты
        var b = new Button { Classes = { "Option" }, Content = g, Margin = new Thickness(6), Tag = o, MinHeight = _rev && _t.Show == "ruby" ? 76 : 0, VerticalAlignment = VerticalAlignment.Stretch };
        b.Click += (_, _) => Choose(b);
        return b;
    }

    void Choose(Button b)
    {
        if (_locked) return;
        var w = W;
        bool ok = ReferenceEquals(b.Tag, w);
        foreach (Button o in _options.Children)
        {
            if (ReferenceEquals(o.Tag, w)) { o.Background = U.B("GoodSoft"); o.BorderBrush = U.B("Good"); }
            else if (o == b) { o.Background = U.B("BadSoft"); o.BorderBrush = U.B("Bad"); }
            else o.Opacity = 0.45;
        }
        if (ok) { Anim.Pop(b, 0.92); if (U.B("Good") is ISolidColorBrush good) Anim.Glow(b, good.Color, U.B("GoodSoft")); }
        else Anim.Shake(b);
        Answered(ok);
    }

    void CheckTyped()
    {
        if (_locked || _mode != "type") return;
        var text = _input.Text ?? "";
        if (text.Trim().Length == 0) return;
        bool ok = MyTests.Check(W, text, _rev);
        _input.IsEnabled = false;
        if (ok) Anim.Pop(_typePanel, 0.95); else Anim.Shake(_typePanel);
        Answered(ok);
    }

    void Answered(bool ok)
    {
        _locked = true;
        var w = W;
        Result(ok);
        if (ProgressStore.AutoSpeakOn) Speech.Say(SpeakOf(w));
        _feedback.Background = U.B(ok ? "GoodSoft" : "BadSoft");
        _feedback.BorderBrush = U.B(ok ? "Good" : "Bad");
        _fbIcon.Text = ok ? "" : "";
        _fbIcon.Foreground = U.B(ok ? "Good" : "Bad");
        _fbTitle.Text = ok ? (_rev ? "Верно!" : "正解！ Верно!") : "Правильно: " + (_rev ? w.Jp : w.Ru);
        _fbTitle.Foreground = U.B(ok ? "Good" : "Bad");
        var reading = w.HasKanji ? $"{w.Jp} — {w.Kana} ({w.Romaji})" : $"{w.Jp} ({w.Romaji})";
        // перевод уже в заголовке «Правильно: …» — в строке разбора только чтение
        _fbText.Text = (ok || _rev ? $"{reading} — {w.Ru}" : reading) + (ok ? "" : "\nЭто слово вернётся в конце.");
        _feedback.IsHitTestVisible = true;
        Anim.FadeUp(_feedback, 0, 8, 220);
        _bar.Value = _idx + 1;
        if (ok) _auto.Start();
    }

    /// <summary>Учёт ответа: ошибка — слово ещё раз в конце (один раз) и в список ошибок на итогах.</summary>
    void Result(bool ok)
    {
        var w = W;
        if (ok)
        {
            Sfx.Ok();
            if (!_wrong.Contains(w)) { _correct++; _xp += 2; }
            Challenges.Bump("correct");
        }
        else
        {
            Sfx.Bad();
            if (_wrong.Add(w)) _queue.Add(w);
        }
    }

    void Next()
    {
        if (!_locked) return;
        _auto.Stop();
        if (_idx + 1 >= _queue.Count) { Finish(); return; }
        _idx++;
        Render();
    }

    // ─────────── Итоги ───────────

    void Finish()
    {
        _auto.Stop();
        _locked = true;
        int total = _set.Count;
        int pct = total == 0 ? 100 : (int)Math.Round(100.0 * (total - _wrong.Count) / total);
        ProgressStore.AddXp(_xp);
        Sfx.Done();
        var wrong = _set.Where(_wrong.Contains).ToList();
        Children.Clear();
        var sp = new StackPanel();
        sp.Children.Add(Results.Build(pct, _xp, new[]
        {
            ("Слов", total.ToString()),
            ("С первого раза", $"{total - wrong.Count} / {total}"),
            ("Режим", ModeLabel(_mode) + (_rev ? " · рус → яп" : " · яп → рус")),
        }, wrong.Count > 0 ? () => Begin(wrong) : () => Begin(_t.Words.Where(w => w.Ru.Length > 0).ToList()), Shell.Back, this,
            againLabel: wrong.Count > 0 ? "Повторить ошибки" : "Ещё раз"));

        if (wrong.Count > 0)
        {
            var list = new StackPanel();
            list.Children.Add(U.T($"ОШИБКИ · {wrong.Count}", "Overline").M(0, 0, 0, 6));
            for (int i = 0; i < wrong.Count; i++)
            {
                var w = wrong[i];
                var g = U.Cols("200", "*", "auto");
                var face = Face(w, _t.Show == "kana" ? "kana" : "ruby", 20).Also(f => f.HorizontalAlignment = HorizontalAlignment.Left);
                g.Children.Add(U.Stack(face, U.T(w.HasKanji && !HasFurigana(face) ? $"{w.Kana} · {w.Romaji}" : w.Romaji, "Muted", 12).Also(U.Preview)).CenterV());
                g.Children.Add(U.T(w.Ru, "Body", 14).Also(t => t.TextWrapping = TextWrapping.Wrap).CenterV().M(10, 0, 10, 0).Col(1));
                g.Children.Add(U.SpeakBtnSmall(SpeakOf(w)).Col(2));
                list.Children.Add(new Border { BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(0, i == 0 ? 0 : 1, 0, 0), Padding = new Thickness(0, 6), Child = g });
            }
            sp.Children.Add(U.Card(list, new Thickness(22, 16, 22, 12)).Also(c => c.MaxWidth = 640).M(0, 8, 0, 0));
        }
        var more = U.Row(10,
            wrong.Count > 0 ? U.Btn("Весь тест заново", () => Begin(_t.Words.Where(w => w.Ru.Length > 0).ToList()), "Ghost", "") : new Border(),
            U.Btn("Все слова — в мои карточки", () =>
            {
                int added = MyTests.AddToCards(_t);
                Shell.Toast(added == 0 ? "Все слова теста уже в твоих карточках" : $"{added} {MainView.Plural(added, "слово добавлено", "слова добавлены", "слов добавлено")} в карточки — придут на повторение", "語");
            }, "Ghost", ""));
        more.HorizontalAlignment = HorizontalAlignment.Center;
        sp.Children.Add(more.M(0, 12, 0, 0));
        Children.Add(new ScrollViewer { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, Content = sp });
    }

    public bool HandleKey(Key key)
    {
        if (Children.Count == 0 || Children[0] != _main) return false;
        if (_mode == "cards")
        {
            if (!_flipped) { if (key is Key.Space or Key.Enter) { Flip(); return true; } return false; }
            if (key is Key.D1 or Key.NumPad1 or Key.Left) { Known(false); return true; }
            if (key is Key.D2 or Key.NumPad2 or Key.Right or Key.Space or Key.Enter) { Known(true); return true; }
            return false;
        }
        if (key is Key.Enter or Key.Space)
        {
            if (_locked) { Next(); return true; }
            if (_mode == "type" && key == Key.Enter) { CheckTyped(); return true; }
            return false;
        }
        if (!_locked && _mode == "choice")
        {
            int n = key switch { Key.D1 or Key.NumPad1 => 1, Key.D2 or Key.NumPad2 => 2, Key.D3 or Key.NumPad3 => 3, Key.D4 or Key.NumPad4 => 4, _ => 0 };
            if (n > 0 && n <= _options.Children.Count) { Choose((Button)_options.Children[n - 1]); return true; }
        }
        return false;
    }

#if DEBUG
    /// <summary>Отладка: ответить неверно / перевернуть карточку — для снимков экрана.</summary>
    public void DebugWrong()
    {
        if (_mode == "choice" && _options.Children.OfType<Button>().FirstOrDefault(o => !ReferenceEquals(o.Tag, W)) is { } b) Choose(b);
        else if (_mode == "type") { _input.Text = "не то"; CheckTyped(); }
        else Flip();
    }
    public void DebugFinish(int wrong)
    {
        foreach (var w in _set.Take(wrong)) _wrong.Add(w);
        _correct = _set.Count - wrong; _xp = _correct * 2;
        Finish();
    }
#endif
}
