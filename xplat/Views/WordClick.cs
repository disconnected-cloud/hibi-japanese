using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>
/// Ctrl+клик по любому японскому слову в программе — окошко словаря с этим словом (QuickDict). Работает на всех страницах
/// сразу: клик перехватывается у корня, до кнопок и карточек, поэтому карточка под словом не нажимается. Только Windows.
/// </summary>
public static class WordClick
{
    static bool Available => OperatingSystem.IsWindows() && !U.Phone;
    static (string text, int index)? _hit;

    public static void Attach(Control root)
    {
        if (!Available) return;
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

    /// <summary>Японский текст под курсором и место в нём; null — там нет японского.</summary>
    public static (string text, int index)? Find(Visual? source, Func<Visual, Point> at)
    {
        foreach (var tb in source?.GetSelfAndVisualDescendants().OfType<TextBlock>() ?? [])
        {
            var p = at(tb);
            var text = tb.Inlines is { Count: > 0 } inlines ? inlines.Text : tb.Text;
            if (!QuickDict.HasJapanese(text) || !new Rect(tb.Bounds.Size).Contains(p) || !tb.IsEffectivelyVisible) continue;
            // фраза с фуриганой — столбики «чтение + знаки» (U.Ruby, читалка): собираем предложение обратно
            if (tb.Parent is StackPanel col && col.Parent is WrapPanel { Tag: "ruby" } wrap)
            {
                string Base(Control c) => c is StackPanel { Children: [.., TextBlock b] } ? b.Text ?? "" : "";
                int start = wrap.Children.TakeWhile(c => c != col).Sum(c => Base(c).Length);
                return (string.Concat(wrap.Children.Select(Base)), start + (tb == col.Children[^1] ? Index(tb, p) ?? 0 : 0));
            }
            if (Index(tb, p) is { } i && i < text!.Length) return (text, i);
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

    /// <summary>Строчка-подсказка для страниц с теорией (на телефоне её нет).</summary>
    public static Control Hint() => Available
        ? U.T("Не знаешь слово? Зажми Ctrl и щёлкни по нему — покажу перевод.", "Muted", 13)
        : new Border();
}
