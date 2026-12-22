using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using RadioButton = Matsubakira.Compat.RadioButton;
using CheckBox = Matsubakira.Compat.CheckBox;
using ToggleButton = Matsubakira.Compat.ToggleButton;
using Path = Avalonia.Controls.Shapes.Path;
using Matsubakira.Controls;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>
/// Прописи: пишешь знак мышью/пером, каждая черта сверяется с KanjiVG (StrokeCheck) —
/// порядок, направление, форма и место. Два режима: «Обводка» — по бледному контуру
/// с точкой начала черты; «Проверка» — на пустой клетке (контур можно оставить бледным
/// или убрать совсем — «по памяти»), три промаха на черте — она показывается, и дальше.
/// </summary>
public sealed class WritingPage : UserControl, IPage, IKeyTarget, IFocusPage
{
    public string Title => "Прописи";
    static readonly double Size = 330;
    // Режим помним до закрытия приложения: кто перешёл на проверку, тот и в следующий раз её ждёт
    static bool _check, _memory;
    readonly List<(string ch, string hint)> _deck;
    int _i, _stroke, _tries, _mistakes, _firstTry, _total, _score, _gen;
    readonly Controls.InkPad _ink = new() { Width = Size, Height = Size };
    readonly Canvas _done = new() { Width = 109, Height = 109, IsHitTestVisible = false };
    readonly Canvas _guide = new() { Width = 109, Height = 109, IsHitTestVisible = false };
    readonly Canvas _flash = new() { Width = 109, Height = 109, IsHitTestVisible = false };
    readonly Canvas _err = new() { Width = 109, Height = 109, IsHitTestVisible = false };
    readonly TextBlock _title = U.T("", "H2", 20), _status = U.T("", "Body", 14), _counter = U.T("", "Muted");
    readonly TextBlock _pct = U.T("", "H1", 40), _pctSub = U.T("", "Muted", 13);
    readonly StackPanel _result = new() { IsVisible = false, Margin = new Thickness(0, 16, 0, 0) };
    readonly Control _memorySwitch;
    List<(Geometry g, Point[] pts)> _expected = new();

    /// <summary>Прописи с проверкой, начиная с данного знака (кнопка «Написать» у кандзи).</summary>
    public static WritingPage For(string ch) =>
        new(Db.Kanji.FirstOrDefault(k => k.Char == ch)?.Level ?? (Kana.All.Any(c => c.Kata == ch) ? "kata" : "kana"), ch);

    /// <param name="level">N5…N1 — кандзи уровня; "kana"/"kata" — хирагана/катакана.</param>
    /// <param name="first">знак, с которого начать (тогда сразу режим проверки)</param>
    public WritingPage(string? level = null, string? first = null)
    {
        level ??= ProgressStore.P.Level is "N4" or "N3" or "N2" or "N1" ? ProgressStore.P.Level : "N5";
        var kana = Kana.All.Where(c => c.Group == Kana.Basic).Select(c => (c.Get(level == "kata"), c.Romaji)).Where(c => Db.Strokes(c.Item1) != null);
        if (level is "kana" or "kata") _deck = kana.Shuffled().Take(10).ToList();
        else
        {
            var kanji = Db.KanjiOf(level).Where(k => Db.Strokes(k.Char) != null).Select(k => (k.Char, k.Ru));
            // Сначала знаки, которые уже изучаются, затем остальные
            _deck = kanji.OrderBy(k => ProgressStore.Card("k:" + k.Item1) == null ? 1 : 0).ThenBy(_ => U.Rng.Next()).Take(10).ToList();
            if (_deck.Count < 3) _deck = kana.Take(10).ToList();
        }
        if (first != null && Db.Strokes(first) != null)
        {
            var hint = Db.Kanji.FirstOrDefault(k => k.Char == first)?.Ru ?? Kana.All.FirstOrDefault(c => c.Hira == first || c.Kata == first)?.Romaji ?? "";
            _deck.RemoveAll(d => d.ch == first);
            _deck.Insert(0, (first, hint));
            if (_deck.Count > 10) _deck.RemoveAt(_deck.Count - 1);
            _check = true;
        }

        _ink.Ink = U.B("Text");
        _ink.StrokeCollected += OnStroke;
        _ink.StrokeStarted += () => _err.Children.Clear(); // красная ошибка висит до следующей черты

        var board = new Grid { Width = Size, Height = Size, VerticalAlignment = VerticalAlignment.Top };
        board.Children.Add(new Border { CornerRadius = new CornerRadius(18), Background = U.B("Surface2"), BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(1) });
        var dash = new Avalonia.Collections.AvaloniaList<double> { 4, 4 };
        board.Children.Add(new Line { StartPoint = new Point(Size / 2, 10), EndPoint = new Point(Size / 2, Size - 10), Stroke = U.B("Stroke"), StrokeDashArray = dash });
        board.Children.Add(new Line { StartPoint = new Point(10, Size / 2), EndPoint = new Point(Size - 10, Size / 2), Stroke = U.B("Stroke"), StrokeDashArray = dash });
        board.Children.Add(new Viewbox { Child = _guide });
        board.Children.Add(new Viewbox { Child = _done });
        board.Children.Add(new Viewbox { Child = _err });
        board.Children.Add(new Viewbox { Child = _flash });
        board.Children.Add(_ink);

        // Обводка / Проверка
        var modes = new WrapPanel();
        foreach (var (name, check) in new[] { ("Обводка", false), ("Проверка", true) })
        {
            var rb = new RadioButton { Classes = { "ChipRadio" }, Content = name, GroupName = "wmode", IsChecked = _check == check };
            rb.Checked += (_, _) => { if (_check == check) return; _check = check; Load(); };
            modes.Children.Add(rb);
        }
        _memorySwitch = U.Switch("По памяти", _memory, on => { _memory = on; DrawGuide(); }, "без бледного контура знака");

        _result.Children.Add(U.T("ВЕРНО С ПЕРВОГО РАЗА", "Overline"));
        _result.Children.Add(_pct);
        _result.Children.Add(_pctSub);
        _result.Children.Add(U.Row(8,
            U.Btn("Следующий знак", Next, "Primary", ""),
            U.Btn("Ещё раз", () => Load(), "", "")).M(0, 12, 0, 0));

        var side = new StackPanel { Margin = new Thickness(28, 0, 0, 0), VerticalAlignment = VerticalAlignment.Top, Width = 320 };
        side.Children.Add(modes.M(0, 0, 0, 14));
        side.Children.Add(_counter);
        side.Children.Add(_title.M(0, 6, 0, 6));
        side.Children.Add(_status.Also(t => t.TextWrapping = TextWrapping.Wrap));
        side.Children.Add(_result);
        side.Children.Add(_memorySwitch.M(0, 14, 0, 0));
        side.Children.Add(U.Row(8,
            U.Btn("Показать порядок", ShowOrder, "Ghost", ""),
            U.Btn("Заново", () => Load(), "Ghost", ""),
            U.Btn("Дальше", Next, "", "")).M(0, 14, 0, 0));
        side.Children.Add(U.T("Пиши каждую черту одним движением. Важно: порядок черт, направление (сверху вниз, слева направо) и место черты в клетке.", "Muted", 12.5).Also(t => t.TextWrapping = TextWrapping.Wrap).M(0, 18, 0, 0));

        if (U.Phone)
        {
            // телефон: без прокрутки — палец на клетке пишет черту, а не листает страницу; клетка по центру,
            // режимы и подсказка — над ней, кнопки — под ней
            side.Children.Remove(modes); side.Children.Remove(_counter); side.Children.Remove(_title); side.Children.Remove(_status);
            side.Children.RemoveAt(side.Children.Count - 1); // длинная подсказка — на телефоне лишняя
            side.Width = double.NaN; side.Margin = new Thickness(0, 12, 0, 0);
            var top = U.Cols("*", "auto");
            top.Children.Add(U.Stack(_counter, _title.M(0, 2, 0, 2)).CenterV());
            top.Children.Add(modes.CenterV().Col(1));
            var col = new StackPanel { Margin = new Thickness(16, 4, 16, 12) };
            col.Children.Add(top);
            col.Children.Add(_status.Also(t => t.TextWrapping = TextWrapping.Wrap).M(0, 2, 0, 10));
            col.Children.Add(board.Also(b => b.HorizontalAlignment = HorizontalAlignment.Center));
            col.Children.Add(side);
            Content = col;
            Load();
            return;
        }
        var row = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        row.Children.Add(board); row.Children.Add(side);
        var root = new StackPanel();
        root.Children.Add(U.Header("書", "Прописи", "Пиши мышью или пером — приложение проверит порядок, направление и форму каждой черты."));
        root.Children.Add(row);
        Content = U.Page(root);
        Load();
    }

    void Load()
    {
        _ink.Clear(); _done.Children.Clear(); _flash.Children.Clear(); _err.Children.Clear();
        _stroke = 0; _tries = 0; _mistakes = 0; _firstTry = 0; _gen++;
        var (ch, hint) = _deck[_i];
        _expected = Db.Strokes(ch)!.Select(d => (Geometry.Parse(d), StrokeCheck.Flatten(d))).ToList();
        _title.Text = $"{ch}  ·  {hint}";
        _counter.Text = $"Знак {_i + 1} из {_deck.Count} · черт: {_expected.Count}";
        _status.Text = _check ? "Напиши знак сам, черта за чертой" : "Обведи черту 1 от точки";
        _status.Foreground = U.B("Muted");
        _result.IsVisible = false;
        _memorySwitch.IsVisible = _check;
        DrawGuide();
    }

    void DrawGuide()
    {
        _guide.Children.Clear();
        if (_check && _memory) return;
        foreach (var (g, _) in _expected)
            _guide.Children.Add(new Path { Data = g, Stroke = U.B("Surface3"), StrokeThickness = 3.6, StrokeLineCap = PenLineCap.Round, Opacity = _check ? 0.6 : 1 });
        // В обводке — точка, откуда начинать следующую черту; в проверке порядок вспоминаешь сам
        if (!_check && _stroke < _expected.Count)
        {
            var start = _expected[_stroke].pts[0];
            var dot = new Ellipse { Width = 5, Height = 5, Fill = U.B("Accent") };
            Canvas.SetLeft(dot, start.X - 2.5); Canvas.SetTop(dot, start.Y - 2.5);
            _guide.Children.Add(dot);
        }
    }

    void OnStroke(Point[] raw)
    {
        if (_stroke >= _expected.Count) return;
        var pts = raw.Select(p => new Point(p.X * 109 / Size, p.Y * 109 / Size)).ToArray();
        if (pts.Length < 2 || StrokeCheck.Length(pts) < 1.5) return; // случайный клик — не черта
        var res = StrokeCheck.Check(pts, _expected.Select(e => e.pts).ToList(), _stroke);
        if (res.Ok) Accept(pts);
        else Miss(pts, res);
        DrawGuide();
    }

    void Accept(Point[] pts)
    {
        if (_tries == 0) _firstTry++;
        _err.Children.Clear();
        Morph(pts, _stroke);
        _stroke++; _tries = 0;
        Sfx.Ok();
        if (_stroke == _expected.Count) Finish();
        else { _status.Text = $"Верно! Черта {_stroke + 1}"; _status.Foreground = U.B("Good"); }
    }

    void Miss(Point[] pts, StrokeCheck.Result res)
    {
        _tries++; _mistakes++;
        Sfx.Bad();
        _err.Children.Add(Ink(pts, U.B("Bad")));
        var hint = StrokeCheck.Hint(res, _expected.Select(e => e.pts).ToList(), _stroke);
        if (_tries >= 3)
        {
            // Три промаха — показываем черту и идём дальше (в счёт «с первого раза» она не попадёт)
            AddDone(_expected[_stroke].g, U.B("Gold"));
            PlayStroke(_stroke);
            _stroke++; _tries = 0;
            if (_stroke == _expected.Count) { Finish(); return; }
            _status.Text = $"{hint}. Вот как пишется эта черта — дальше черта {_stroke + 1}";
        }
        else
        {
            _status.Text = hint;
            PlayStroke(_stroke);
        }
        _status.Foreground = U.B("Bad");
    }

    static Polyline Ink(IEnumerable<Point> pts, IBrush b) =>
        new() { Points = pts.ToList(), Stroke = b, StrokeThickness = 3.8, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round };

    void AddDone(Geometry g, IBrush b) =>
        _done.Children.Add(new Path { Data = g, Stroke = b, StrokeThickness = 3.8, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round });

    /// <summary>Принятая черта зелёной линией «перетекает» в эталонную, та вспыхивает зелёным и темнеет до цвета чернил.</summary>
    void Morph(Point[] user, int i)
    {
        var g = _expected[i].g;
        if (Anim.Lite) { AddDone(g, U.B("Text")); return; }
        Point[] a = StrokeCheck.Resample(user), b = StrokeCheck.Resample(_expected[i].pts);
        var line = Ink(a, U.B("Good"));
        int gen = _gen;
        _flash.Children.Add(line);
        Anim.Run((line, "morph"), 0, 1, 240, t => line.Points = a.Select((p, k) => p + (b[k] - p) * t).ToList(), Ease.CubicOut, 0, () =>
        {
            _flash.Children.Remove(line);
            if (gen != _gen) return; // пока шла анимация, знак начали заново или сменили
            AddDone(g, U.B("Text"));
            var glow = new Path { Data = g, Stroke = U.B("Good"), StrokeThickness = 4.4, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round };
            _flash.Children.Add(glow);
            Anim.Opacity(glow, 1, 0, 500, 120, () => _flash.Children.Remove(glow));
        });
    }

    /// <summary>Верная черта прорисовывается от начала к концу (как в анимации порядка черт) и гаснет.</summary>
    void PlayStroke(int i)
    {
        _flash.Children.Clear();
        var (len, _) = SvgPath.Measure(Db.Strokes(_deck[_i].ch)![i]);
        double units = len / 4.2 + 1;
        var path = new Path
        {
            Data = _expected[i].g, Stroke = U.B("Accent"), StrokeThickness = 4.2, StrokeLineCap = PenLineCap.Round, StrokeJoin = PenLineJoin.Round,
            StrokeDashArray = new Avalonia.Collections.AvaloniaList<double> { units, units * 2 }, StrokeDashOffset = Anim.Lite ? 0 : units,
        };
        _flash.Children.Add(path);
        int dur = (int)Math.Clamp(len * 9, 260, 800);
        if (!Anim.Lite) Anim.Run((path, "dash"), units, 0, dur, v => path.StrokeDashOffset = v, Ease.SineInOut, 120);
        Anim.Opacity(path, 1, 0, 500, dur + 900, () => _flash.Children.Remove(path));
    }

    void ShowOrder()
    {
        _flash.Children.Clear();
        var sv = new StrokeView(_deck[_i].ch, 109, plain: true, ink: U.B("Accent"), thick: 3.6);
        _flash.Children.Add(sv);
        sv.Play(1.2);
    }

    void Finish()
    {
        int n = _expected.Count, pct = (int)Math.Round(100.0 * _firstTry / n);
        _score += pct; _total++;
        _status.Text = pct == 100 ? "Идеально! Все черты верно 完璧" : $"Готово! Ошибок: {_mistakes}";
        _status.Foreground = U.B(pct == 100 ? "Good" : "Gold");
        _pct.Foreground = U.B(pct >= 80 ? "Good" : pct >= 50 ? "Gold" : "Bad");
        _pctSub.Text = $"{_firstTry} из {n} {MainView.Plural(n, "черты", "черт", "черт")}";
        _result.IsVisible = true;
        Anim.CountUp(_pct, pct, "%");
        Anim.FadeUp(_result, 0, 10, 300);
        // Опыт как раньше; в проверке (тем более по памяти) — чуть больше
        ProgressStore.AddXp(pct == 100 ? (_check ? (_memory ? 8 : 6) : 5) : 3);
        Speech.Say(_deck[_i].ch);
        Sfx.Done();
    }

    void Next()
    {
        if (_i + 1 >= _deck.Count)
        {
            Shell.Toast($"Прописи завершены: в среднем {(_total == 0 ? 0 : _score / _total)}% черт с первого раза", "書");
            Shell.Back();
            return;
        }
        _i++;
        Load();
    }

#if DEBUG
    /// <summary>
    /// Для снимков: первые семь черт написаны верно (чуть криво), восьмая — задом наперёд.
    /// all — дописать знак до конца (третья черта сначала задом наперёд) и показать итог.
    /// </summary>
    public void DebugHalf(bool all = false)
    {
        var r = new Random(3);
        Point[] Px(IEnumerable<Point> p) => p.Select(q => new Point(q.X * Size / 109 + r.NextDouble() * 3, q.Y * Size / 109 + r.NextDouble() * 3)).ToArray();
        if (all)
        {
            for (int i = 0; i < _expected.Count; i++)
            {
                if (i == 2) OnStroke(Px(_expected[i].pts.Reverse()));
                OnStroke(Px(_expected[i].pts));
            }
            return;
        }
        for (int i = 0; i < Math.Min(7, _expected.Count - 1); i++) OnStroke(Px(_expected[i].pts));
        OnStroke(Px(_expected[_stroke].pts.Reverse()));
    }
#endif

    public bool HandleKey(Key key)
    {
        if (key == Key.Enter) { Next(); return true; }
        return false;
    }
}
