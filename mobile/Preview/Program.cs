using Avalonia;
using Matsubakira.Services;

namespace Matsubakira.Phone;

static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        ProgressStore.Load();
        return App.WithFonts(AppBuilder.Configure<App>()).UsePlatformDetect().LogToTrace().StartWithClassicDesktopLifetime(args);
    }
}
