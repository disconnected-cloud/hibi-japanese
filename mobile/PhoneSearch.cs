using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Matsubakira.Services;

namespace Matsubakira.Phone;

/// <summary>Поиск на телефоне: поле сразу с клавиатурой, результаты — строками под палец (разделы, уроки, юниты, слова, словарь).</summary>
public sealed class PhoneSearch : UserControl, IPage
{
    public string Title => "Поиск";

    // на компьютере в палитре есть пункты про клавиатуру и окно — на телефоне их нет
    static readonly HashSet<string> Hidden = new() { "Горячие клавиши", "Свернуть / развернуть меню" };

    readonly TextBox _box = new() { FontSize = 17, Height = 50, Watermark = "Раздел, урок, слово по-русски или по-японски", VerticalContentAlignment = VerticalAlignment.Center };
    readonly StackPanel _list = new();
    readonly DispatcherTimer _debounce = new() { Interval = TimeSpan.FromMilliseconds(120) };

    public PhoneSearch()
    {
        var sp = new StackPanel();
        sp.Children.Add(_box);
        sp.Children.Add(_list.M(0, 10, 0, 0));
        Content = PhoneUi.Page(sp);
        _debounce.Tick += (_, _) => { _debounce.Stop(); Refresh(); };
        _box.TextChanged += (_, _) => { _debounce.Stop(); _debounce.Start(); };
        _box.KeyDown += (_, e) => { if (e.Key == Key.Enter && _first != null) { e.Handled = true; _first(); } };
        Loaded += (_, _) => Dispatcher.UIThread.Post(() => _box.Focus(), DispatcherPriority.Background);
        Refresh();
    }

    Action? _first;

    void Refresh()
    {
        var items = Controls.Palette.Find(_box.Text ?? "").Where(i => !Hidden.Contains(i.Title)).ToList();
        _list.Children.Clear();
        _first = items.Count > 0 ? items[0].Go : null;
        if (items.Count == 0) { _list.Children.Add(U.T("Ничего не нашлось — попробуй другое слово", "Muted", 14).M(4, 8, 0, 0)); return; }
        foreach (var it in items)
        {
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("40,*"), MinHeight = 52 };
            g.Children.Add(U.Jp(it.Icon, 20, U.B("Accent"), true).CenterV());
            g.Children.Add(U.Stack(
                U.T(it.Title, "H3", 15).Also(t => { t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxLines = 1; }),
                U.T(it.Sub, "Muted", 12.5).Also(t => { t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxLines = 1; })).CenterV().Col(1));
            var row = new Border { Child = g, Padding = new Thickness(8, 6), CornerRadius = new CornerRadius(12), Background = Brushes.Transparent };
            var go = it.Go;
            PhoneUi.Tappable(row, go);
            _list.Children.Add(row);
        }
    }
}
