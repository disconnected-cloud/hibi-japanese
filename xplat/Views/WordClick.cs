using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>
/// Ctrl+клик по любому японскому слову в программе — окошко словаря с этим словом (QuickDict). Работает на всех страницах
/// сразу: клик перехватывается у корня, до кнопок и карточек, поэтому карточка под словом не нажимается.
/// Телефон: долгое нажатие на слово — на любой странице, а в уроках и юнитах хватает простого нажатия; слово — листом снизу.
/// </summary>
public static class WordClick
{
    static (string text, int index)? _hit;

    public static void Attach(Control root)
    {
        if (U.Phone) { AttachTouch(root); return; }
        if (!OperatingSystem.IsWindows()) return;
        root.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            _hit = null;
            if (e.KeyModifiers != KeyModifiers.Control || !e.GetCurrentPoint(root).Properties.IsLeftButtonPressed) return;
            _hit = Find(e.Source as Visual, v => e.GetPosition(v));
            e.Handled = _hit != null;
        }, RoutingStrategies.Tunnel);
        // окошко — на отпускание кнопки: U.OnClick срабатывает тоже на отпускание, и его нужно остановить
        root.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (_hit is not { } h) return;
            _hit = null;
            e.Handled = true;
            QuickDict.ShowWord(h.text, h.index, root.PointToScreen(e.GetPosition(root)));
        }, RoutingStrategies.Tunnel);
    }

    static void AttachTouch(Control root)
    {
        IPointer? finger = null;
        (string text, int index)? word = null; // ищем сразу при касании: к концу удержания экран мог перестроиться
        Point at = default;
        ulong since = 0;
        bool held = false;
        bool Open()
        {
            if (word is not { } h) return false;
            held = true;
            finger?.Capture(null); // кнопка или карточка под пальцем уже не нажмётся
            QuickDict.ShowWordSheet(h.text, h.index);
            return true;
        }

        // Удержание считаем сами, а не событием Holding: пока страница дорисовывается, любой таймер опаздывает, и долгое
        // нажатие превращалось в обычное (в квизе — в ответ). Таймер лишь открывает лист раньше, чем поднимут палец;
        // решает время самого касания. Порог системный: при другом между нажатием и удержанием был бы зазор.
        var hold = new DispatcherTimer(DispatcherPriority.Background);
        hold.Tick += (_, _) => { hold.Stop(); Open(); };
        root.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            (finger, at, since, held) = (e.Pointer, e.GetPosition(root), e.Timestamp, false);
            word = e.Source is Visual v && v.FindAncestorOfType<TextBox>(true) == null ? Find(v, e.GetPosition) : null;
            hold.Stop();
            hold.Interval = TopLevel.GetTopLevel(root)?.PlatformSettings?.HoldWaitDuration ?? TimeSpan.FromMilliseconds(300);
            hold.Start();
        }, RoutingStrategies.Tunnel);
        root.AddHandler(InputElement.PointerMovedEvent, (_, e) => { var d = e.GetPosition(root) - at; if (e.Pointer == finger && Math.Abs(d.X) + Math.Abs(d.Y) > 10) hold.Stop(); }, RoutingStrategies.Tunnel, true);
        root.AddHandler(Gestures.ScrollGestureEvent, (_, _) => hold.Stop(), RoutingStrategies.Bubble, true);
        root.AddHandler(InputElement.PointerReleasedEvent, (_, e) =>
        {
            if (!hold.IsEnabled || e.Pointer != finger) return; // палец сдвинулся, лист уже открыт или это другой палец
            hold.Stop();
            if (e.Timestamp - since >= hold.Interval.TotalMilliseconds && Open()) e.Handled = true;
        }, RoutingStrategies.Tunnel, true);
        InputElement.TappedEvent.AddClassHandler<InputElement>((_, e) => { if (held) e.Handled = true; }); // раньше всех обработчиков нажатия
        root.AddHandler(InputElement.TappedEvent, (_, e) => { if (IsPlainLessonText(e.Source as Visual) && Open()) e.Handled = true; });
    }

    /// <summary>Текст урока или юнита, на котором нет своего нажатия (кнопки, карточки с U.OnClick).</summary>
    static bool IsPlainLessonText(Visual? source)
    {
        foreach (var v in source?.GetSelfAndVisualAncestors() ?? [])
        {
            if (v is GrammarLessonPage or UnitPage) return true;
            if (v is Button or InputElement { Focusable: true, Cursor: not null }) return false;
        }
        return false;
    }

    /// <summary>Японский текст под курсором и место в нём; null — там нет японского.</summary>
    public static (string text, int index)? Find(Visual? source, Func<Visual, Point> at)
    {
        foreach (var tb in source?.GetSelfAndVisualDescendants().OfType<TextBlock>() ?? [])
        {
            var p = at(tb);
            var text = tb.Inlines is { Count: > 0 } inlines ? inlines.Text : tb.Text;
            if (!QuickDict.HasJapanese(text) || !new Rect(tb.Bounds.Size).Contains(p) || !tb.IsEffectivelyVisible || !tb.IsHitTestVisible) continue; // и не декоративный иероглиф в шапке
            // фраза с фуриганой — столбики «чтение + знаки» (U.Ruby, читалка): собираем предложение обратно
            if (tb.Parent is StackPanel col && col.Parent is WrapPanel { Tag: "ruby" } wrap)
            {
                string Base(Control c) => c is StackPanel { Children: [.., TextBlock b] } ? b.Text ?? "" : "";
                int at0 = wrap.Children.TakeWhile(c => c != col).Sum(c => Base(c).Length) + (tb == col.Children[^1] ? Index(tb, p) ?? 0 : 0);
                var phrase = string.Concat(wrap.Children.Select(Base));
                return at0 < phrase.Length && PhraseScan.Letter(phrase[at0]) ? (phrase, at0) : null;
            }
            if (Index(tb, p) is { } i && i < text!.Length && PhraseScan.Letter(text[i])) return (text, i);
        }
        return null;
    }

    static int? Index(TextBlock tb, Point p)
    {
        p -= new Point(tb.Padding.Left, tb.Padding.Top);
        int i = tb.TextLayout.HitTestPoint(p).CharacterHit.FirstCharacterIndex;
        // попали ли в сам знак, а не в пустоту справа от строки (IsInside у TextLayout в длинных абзацах ошибается)
        return tb.TextLayout.HitTestTextPosition(i).Inflate(3).Contains(p) ? i : null;
    }

    /// <summary>Строчка-подсказка для страниц с теорией.</summary>
    public static Control Hint() => U.Phone || OperatingSystem.IsWindows()
        ? U.T(U.Phone ? "Не знаешь слово? Нажми на него — покажу перевод." : "Не знаешь слово? Зажми Ctrl и щёлкни по нему — покажу перевод.", "Muted", 13)
        : new Border();
}
