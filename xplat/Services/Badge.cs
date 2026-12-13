using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Matsubakira.Services;

/// <summary>
/// Иконка приложения со значком числа карточек к повторению — для панели задач и трея.
/// Рисуется на лету: иконка Hibi и кружок с числом (обводка кружка — под светлую или тёмную панель).
/// </summary>
public static class Badge
{
    static int _lastCount = -1;
    static bool _lastLight;

    /// <summary>Тема панели задач Windows: светлая или тёмная (в Linux берём тему приложения наоборот — панели обычно тёмные).</summary>
    static (long at, bool light) _theme = (long.MinValue, false);

    /// <summary>Светлая ли панель задач. Реестр читается не чаще раза в минуту: значок обновляется на каждый ответ (раздел 6).</summary>
    public static bool LightTaskbar()
    {
        if (!OperatingSystem.IsWindows()) return false;
        if (Environment.TickCount64 - _theme.at < 60_000) return _theme.light;
        bool light;
        try
        {
            using var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            light = k?.GetValue("SystemUsesLightTheme") is int v && v == 1;
        }
        catch { light = false; } // реестр недоступен — тёмная панель по умолчанию
        _theme = (Environment.TickCount64, light);
        return light;
    }

    /// <summary>PNG-картинка иконки size×size.</summary>
    public static byte[] Render(int count, bool light, int size)
    {
        var root = new Grid { Width = size, Height = size };
        // сама иконка Hibi (персонаж на красном солнце); число — кружком поверх
        if (AppIcon() is { } icon)
        {
            var img = new Image { Source = icon, Width = size, Height = size };
            RenderOptions.SetBitmapInterpolationMode(img, BitmapInterpolationMode.HighQuality);
            root.Children.Add(img);
        }
        if (count > 0)
        {
            var text = count > 99 ? "99+" : count.ToString();
            double d = size * (text.Length > 2 ? 0.62 : 0.52);
            root.Children.Add(new Border
            {
                Width = Math.Max(d, size * 0.3 * text.Length), Height = d, CornerRadius = new CornerRadius(d / 2),
                HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Bottom,
                Background = new SolidColorBrush(Color.Parse("#E5484D")),
                BorderBrush = new SolidColorBrush(Color.Parse(light ? "#F3F3F3" : "#202020")), BorderThickness = new Thickness(Math.Max(1, size / 24.0)),
                Child = new TextBlock
                {
                    Text = text, FontSize = d * (text.Length > 2 ? 0.48 : 0.62), FontWeight = FontWeight.Bold, Foreground = Brushes.White,
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                },
            });
        }
        root.Measure(new Size(size, size));
        root.Arrange(new Rect(0, 0, size, size));
        using var rtb = new RenderTargetBitmap(new PixelSize(size, size));
        rtb.Render(root);
        using var ms = new MemoryStream();
        rtb.Save(ms);
        return ms.ToArray();
    }

    static Bitmap? _icon;
    static Bitmap? AppIcon()
    {
        try { return _icon ??= new Bitmap(Avalonia.Platform.AssetLoader.Open(new Uri("avares://Kotodama/Assets/app.png"))); }
        catch (Exception e) { CrashReport.Warn("Иконка приложения", e); return null; }
    }

    /// <summary>Обновить иконку окна (панель задач) и трея, если число карточек или тема изменились.</summary>
    public static void Update(Window w)
    {
        int due = ProgressStore.DueCount();
        bool light = LightTaskbar();
        if (due == _lastCount && light == _lastLight) return;
        _lastCount = due; _lastLight = light;
        try
        {
            var big = Render(due, light, 64);
            w.Icon = new WindowIcon(new MemoryStream(big));
            Tray.SetIcon(Render(due, light, 32), due);
        }
        catch (Exception e) { CrashReport.Warn("Значок с числом карточек", e); }
    }
}
