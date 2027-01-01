using Avalonia;
using Avalonia.Controls;
using Matsubakira.Services;

namespace Matsubakira.Phone;

/// <summary>Окно-превью телефона на компьютере: экран 6,67″ (393×873 dp) — для проверки раскладки без эмулятора.</summary>
public static class PhoneWindow
{
    public static Window Create()
    {
        var args = Environment.GetCommandLineArgs();
        bool snap = args.Any(a => a is "--snap" or "--snapall" or "--taptest");
        if (snap) { Shell.TestRun = true; Platform.AudioPlayer.Muted = true; ProgressStore.ReadOnly = true; }
        double w = 393, h = 873;
        if (Environment.GetEnvironmentVariable("HIBI_PHONE_SIZE")?.Split('x') is [var sw, var sh] && double.TryParse(sw, out var w2) && double.TryParse(sh, out var h2)) { w = w2; h = h2; }
        var win = new Window
        {
            Title = "Hibi · телефон", Width = w, Height = h, CanResize = true, Background = U.B("Bg"),
            Content = new MainView(),
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        if (snap) { win.ShowActivated = false; win.ShowInTaskbar = false; win.SystemDecorations = SystemDecorations.None; win.WindowStartupLocation = WindowStartupLocation.Manual; win.Position = new PixelPoint(-20000, 0); }
        return win;
    }
}
