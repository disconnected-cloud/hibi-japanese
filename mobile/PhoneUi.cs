using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Matsubakira.Services;

namespace Matsubakira.Phone;

/// <summary>Кирпичики телефонных экранов: страница с прокруткой, карточка-кнопка, большая кнопка под палец (от 48 dp).</summary>
public static class PhoneUi
{
    public static ScrollViewer Page(Control content) => new()
    {
        HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled,
        Content = new Border { Padding = new Thickness(16, 4, 16, 28), Child = content },
    };

    /// <summary>Карточка; tap — нажатие (жест «тап»: при прокрутке пальцем не срабатывает).</summary>
    public static Border Card(Control child, Action? tap = null)
    {
        var b = new Border { Classes = { "Card" }, Child = child, Padding = new Thickness(16, 14) };
        if (tap != null) Tappable(b, tap);
        return b;
    }

    public static T Tappable<T>(T el, Action tap) where T : Control
    {
        el.Tapped += (_, e) => { if (e.Source is Button or TextBlock { Parent: Button }) return; tap(); };
        el.Cursor = Cursors.Hand;
        el.Focusable = true;
        el.KeyDown += (_, e) => { if (e.Key is Key.Enter or Key.Space) { e.Handled = true; tap(); } };
        // отклик на касание: карточка чуть темнеет, пока палец на ней
        el.PointerPressed += (_, _) => el.Opacity = 0.75;
        el.PointerReleased += (_, _) => el.Opacity = 1;
        el.PointerCaptureLost += (_, _) => el.Opacity = 1;
        return el;
    }

    public static Button BigBtn(string text, Action click, bool primary = false)
    {
        var b = new Button
        {
            Height = 50, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center,
            VerticalContentAlignment = VerticalAlignment.Center, Padding = new Thickness(12, 0), FontSize = 15,
            Content = new TextBlock { Text = text, TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 1, FontWeight = primary ? FontWeight.SemiBold : FontWeight.Normal },
        };
        b.Classes.Add(primary ? "Primary" : "Outline");
        b.Click += (_, _) => click();
        return b;
    }

    /// <summary>Строка-ссылка: значок, название, подпись и стрелка; вся строка нажимается.</summary>
    public static Border Row(string icon, string title, string sub, Action go)
    {
        var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        g.Children.Add(Controls.Art.Icon(icon, 40).CenterV());
        g.Children.Add(U.Stack(U.T(title, "H3", 16), U.T(sub, "Muted", 13)).CenterV().M(14, 0, 8, 0).Col(1));
        g.Children.Add(Controls.Art.Glyph("back", 18, U.B("Faint")).Also(x => x.RenderTransform = new ScaleTransform(-1, 1)).CenterV().Col(2));
        return Card(g, go).Also(c => c.Padding = new Thickness(14, 12));
    }
}
