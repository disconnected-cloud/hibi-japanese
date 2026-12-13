using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform;
using Avalonia.Threading;
using Matsubakira.Services;
using Matsubakira.Views;
using RadioButton = Matsubakira.Compat.RadioButton;

namespace Matsubakira;

// Боковая панель и тост (часть MainView)
public partial class MainView : UserControl
{
    // ─────────── Боковая панель ───────────
    Control BuildSidebar()
    {
        var dock = new DockPanel();
        var logo = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(26, 20, 0, 22) };
        logo.Children.Add(new TextBlock { Text = "日", FontFamily = U.R<FontFamily>("JpSerif"), FontSize = 24, Foreground = U.B("Accent"), VerticalAlignment = VerticalAlignment.Center });
        logo.Children.Add(_logoText = new StackPanel
        {
            Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                new TextBlock { Text = "Hibi", FontSize = 15, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = "日本語を学ぼう", FontFamily = U.R<FontFamily>("JpFont"), FontSize = 12, Foreground = U.B("Faint") },
            },
        });
        DockPanel.SetDock(logo, Dock.Top);
        dock.Children.Add(logo);

        // Сводка внизу: серия, уровень, цель дня
        _streak.FontWeight = FontWeight.SemiBold; _streak.FontSize = 13; _streak.Margin = new Thickness(8, 0, 0, 0); _streak.VerticalAlignment = VerticalAlignment.Center;
        _levelText.FontSize = 12; _levelText.Foreground = U.B("Muted"); _levelText.HorizontalAlignment = HorizontalAlignment.Right; _levelText.VerticalAlignment = VerticalAlignment.Center;
        _goalText.FontSize = 12; _goalText.Foreground = U.B("Faint"); _goalText.HorizontalAlignment = HorizontalAlignment.Right;
        _goalBar.Foreground = U.B("Gold");
        // толще и со скруглением: тонкие полоски на тёмном фоне почти не читались (7.1)
        foreach (var bar in new[] { _goalBar, _xpBar }) { bar.Height = 6; bar.MinHeight = 6; bar.CornerRadius = new CornerRadius(3); }
        _xpBar.Margin = new Thickness(0, 5, 0, 0);
        _xpBar.Tip("Прогресс до следующего уровня");
        var top = new Grid();
        _flame = Controls.Art.Icon("flame", 22);
        top.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Children = { _flame, _streak } });
        top.Children.Add(_levelText);
        var goalRow = new Grid { Margin = new Thickness(0, 8, 0, 5) };
        goalRow.Children.Add(new TextBlock { Text = "Сегодня", FontSize = 12, Foreground = U.B("Faint") });
        goalRow.Children.Add(_goalText);
        var summary = new Border
        {
            Margin = new Thickness(14, 6, 14, 12), Padding = new Thickness(12, 10), CornerRadius = new CornerRadius(14),
            Background = U.B("Surface"), BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(1),
            Child = new StackPanel { Children = { top, goalRow, _goalBar, _xpBar } },
        };
        _summary = summary;
        // свёрнутое меню: вместо сводки — огонёк серии с числом дней
        _railStreak.FontSize = 12; _railStreak.FontWeight = FontWeight.SemiBold; _railStreak.HorizontalAlignment = HorizontalAlignment.Center;
        _summaryRail = new StackPanel { IsVisible = false, Margin = new Thickness(0, 6, 0, 14), HorizontalAlignment = HorizontalAlignment.Center, Children = { Controls.Art.Icon("flame", 26).Center(), _railStreak.M(0, 4, 0, 0) } };
        ToolTip.SetTip(_summaryRail, "Серия дней подряд");
        var bottom = new StackPanel();
        // кнопка «свернуть меню» (Ctrl+B)
        _railBtn = new Button { Classes = { "Ghost" }, HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Left, Margin = new Thickness(12, 0, 12, 2), Padding = new Thickness(14, 6) };
        _railBtn.Click += (_, _) => ToggleRail();
        bottom.Children.Add(_railBtn);
        bottom.Children.Add(summary);
        bottom.Children.Add(_summaryRail);
        DockPanel.SetDock(bottom, Dock.Bottom);
        dock.Children.Add(bottom);

        // Меню со скользящей подложкой выбранного пункта
        _navIndicator.VerticalAlignment = VerticalAlignment.Top; _navIndicator.Height = 34; _navIndicator.Margin = new Thickness(12, 0);
        _navIndicator.CornerRadius = new CornerRadius(10); _navIndicator.Background = U.B("SelectedTint"); _navIndicator.Opacity = 0; _navIndicator.IsHitTestVisible = false;
        _navIndicator.RenderTransform = _navShift;
        _navIndicator.Child = new Border { Width = 3, Height = 16, CornerRadius = new CornerRadius(2), Background = U.B("Accent"), HorizontalAlignment = HorizontalAlignment.Left };
        void Item(string key, string icon, object content)
        {
            // своя кисть у каждого пункта: серая, а у выбранного — цвет акцента
            var brush = new SolidColorBrush(((ISolidColorBrush)U.B("Muted")).Color);
            var rb = new RadioButton { Tag = Controls.Art.MonoIcon(icon, 24, brush), Content = content, GroupName = "nav" };
            _navLabels[rb] = content as string ?? "Повторение";
            rb.Classes.Add("NavItem");
            rb.Checked += (_, _) => { brush.Color = ((ISolidColorBrush)U.B("Accent")).Color; MoveNavIndicator(rb); if (!_quietNav) ShowRoot(key); };
            // «Все разделы» уже подсвечены, пока открыт раздел из них — клик возвращает к плиткам
            rb.Click += (_, _) => { if (_rootKey != key && _navItems.ContainsKey(key)) ShowRoot(key); };
            rb.Unchecked += (_, _) => brush.Color = ((ISolidColorBrush)U.B("Muted")).Color;
            _navItems[key] = rb;
            _nav.Children.Add(rb);
        }
        _dueText.FontSize = 12; _dueText.FontWeight = FontWeight.SemiBold; _dueText.Foreground = U.B("OnAccent");
        _dueBadge.HorizontalAlignment = HorizontalAlignment.Right; _dueBadge.Background = U.B("Accent"); _dueBadge.CornerRadius = new CornerRadius(8);
        _dueBadge.Padding = new Thickness(6, 0); _dueBadge.IsVisible = false; _dueBadge.Child = _dueText;
        // в меню — главное; остальные разделы плитками в «Разделах» (меню без прокрутки)
        Item("home", "home", "Главная");
        Item("path", "path", "Путь обучения");
        Item("review", "review", new Grid { Width = 128, Children = { new TextBlock { Text = "Повторение" }, _dueBadge } });
        Item("words", "words", "Слова");
        Item("kanji", "kanji", "Кандзи");
        Item("grammar", "grammar", "Грамматика");
        Item("speech", "speech", "Говорение");
        Item("dict", "dict", "Словарь");
        Item("more", "grid", "Все разделы");
        Item("settings", "settings", "Настройки");

        var navGrid = new Grid { Children = { _navIndicator, _nav } };
        dock.Children.Add(new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, Content = navGrid });
        ApplyRail(false);
        return dock;
    }

    // ─────────── Свёрнутое меню («рельс»): только иконки ───────────
    StackPanel? _logoText, _summaryRail;
    Border? _summary;
    Button? _railBtn;
    readonly TextBlock _railStreak = new();
    readonly Dictionary<RadioButton, string> _navLabels = new();
    bool _narrow;   // окно уже 980 px — меню сворачивается само
    const double SideFull = 232, SideRail = 76;

    bool Rail => ProgressStore.P.SidebarRail || _narrow;
    double SideWidth => Rail ? SideRail : SideFull;

    public void ToggleRail()
    {
        if (_narrow && !ProgressStore.P.SidebarRail) { Shell.Toast("Окно узкое — меню свёрнуто автоматически. Расширь окно, чтобы развернуть.", "≡"); return; }
        ProgressStore.P.SidebarRail = !ProgressStore.P.SidebarRail;
        ProgressStore.Notify();
        ApplyRail(true);
    }

    void OnWidthChanged(double w)
    {
        bool narrow = w < 980;
        if (narrow == _narrow) return;
        _narrow = narrow;
        ApplyRail(true);
    }

    void ApplyRail(bool animate)
    {
        bool rail = Rail;
        foreach (var (rb, label) in _navLabels)
        {
            if (rail) rb.Classes.Add("Rail"); else rb.Classes.Remove("Rail");
            ToolTip.SetTip(rb, rail ? label : null);
            ToolTip.SetPlacement(rb, PlacementMode.Right);
        }
        if (_logoText != null) _logoText.IsVisible = !rail;
        if (_summary != null) _summary.IsVisible = !rail;
        if (_summaryRail != null) _summaryRail.IsVisible = rail;
        if (_railBtn != null)
        {
            var g = new StackPanel { Orientation = Orientation.Horizontal };
            g.Children.Add(Controls.Art.Glyph(rail ? "next" : "prev", 12, U.B("Faint")).Also(c => c.Margin = new Thickness(6, 0, 0, 0)));
            if (!rail) g.Children.Add(new TextBlock { Text = "Свернуть меню", FontSize = 12, Foreground = U.B("Faint"), Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            _railBtn.Content = g;
            ToolTip.SetTip(_railBtn, rail ? "Развернуть меню (Ctrl+B)" : "Ctrl+B");
        }
        if (!_sidebar.IsVisible) return;
        double from = _sideCol.Width.Value, to = SideWidth;
        if (animate && Math.Abs(from - to) > 1) Anim.Run((_sideCol, "w"), from, to, 220, v => _sideCol.Width = new GridLength(v), Ease.QuinticOut);
        else _sideCol.Width = new GridLength(to);
        if (_navItems.TryGetValue(_navItems.ContainsKey(_rootKey) ? _rootKey : "more", out var cur)) Dispatcher.UIThread.Post(() => MoveNavIndicator(cur), DispatcherPriority.Loaded);
    }

    /// <summary>Подложка выбранного пункта плавно «переезжает» к новому пункту.</summary>
    void MoveNavIndicator(Control item, int tries = 0)
    {
        // скрытое меню (режим фокуса) никогда не получит размер — без этой проверки вызов
        // бесконечно перепланировал сам себя и занимал поток интерфейса
        if (!_sidebar.IsVisible) return;
        if (!item.IsArrangeValid || item.Bounds.Height == 0)
        {
            if (tries < 20) Dispatcher.UIThread.Post(() => MoveNavIndicator(item, tries + 1), DispatcherPriority.Loaded);
            return;
        }
        var p = item.TranslatePoint(new Point(0, 0), _nav);
        if (p == null) return;
        double y = p.Value.Y;
        bool first = _navIndicator.Opacity == 0;
        _navIndicator.Opacity = 1;
        if (first) _navShift.Y = y;
        else Anim.Run((_navShift, "y"), _navShift.Y, y, 320, v => _navShift.Y = v, Ease.QuinticOut);
    }

    Border BuildToast()
    {
        _toastJp.FontFamily = U.R<FontFamily>("JpSerif"); _toastJp.FontSize = 18; _toastJp.Foreground = U.B("Accent");
        _toastJp.VerticalAlignment = VerticalAlignment.Center; _toastJp.Margin = new Thickness(0, 0, 12, 0);
        _toastText.FontSize = 13.5; _toastText.VerticalAlignment = VerticalAlignment.Center; _toastText.TextWrapping = TextWrapping.Wrap; _toastText.MaxWidth = 640;
        _toast.HorizontalAlignment = HorizontalAlignment.Center; _toast.VerticalAlignment = VerticalAlignment.Bottom; _toast.Margin = new Thickness(0, 0, 0, 28);
        _toast.Background = U.B("Surface3"); _toast.BorderBrush = U.B("StrokeStrong"); _toast.BorderThickness = new Thickness(1);
        _toast.CornerRadius = new CornerRadius(12); _toast.Padding = new Thickness(18, 10); _toast.Opacity = 0; _toast.IsHitTestVisible = false;
        _toast.BoxShadow = BoxShadows.Parse("0 6 24 0 #59000000");
        _toast.Child = new StackPanel { Orientation = Orientation.Horizontal, Children = { _toastJp, _toastText } };
        return _toast;
    }

}
