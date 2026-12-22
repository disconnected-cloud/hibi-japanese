using Android.App;
using Android.Content;
using Android.OS;

namespace Matsubakira.Droid;

/// <summary>
/// Перезапуск (смена темы, импорт прогресса): прозрачный экран в отдельном процессе завершает основной и открывает
/// приложение заново. Будильник для этого не годится: с Android 10 запуск экрана из фона запрещён, и Hibi просто закрывался.
/// </summary>
[Activity(Process = ":restart", Theme = "@android:style/Theme.Translucent.NoTitleBar", Exported = false, ExcludeFromRecents = true, NoHistory = true)]
public sealed class RestartActivity : Activity
{
    const string PidKey = "pid";

    public static void Start(Context ctx)
    {
        var i = new Intent(ctx, typeof(RestartActivity)).PutExtra(PidKey, Process.MyPid());
        i.AddFlags(ActivityFlags.NewTask);
        ctx.StartActivity(i);
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        base.OnCreate(savedInstanceState);
        int pid = Intent?.GetIntExtra(PidKey, -1) ?? -1;
        if (pid > 0 && pid != Process.MyPid()) Process.KillProcess(pid);
        var open = PackageManager?.GetLaunchIntentForPackage(PackageName!);
        if (open != null)
        {
            open.AddFlags(ActivityFlags.NewTask | ActivityFlags.ClearTask);
            StartActivity(open);
        }
        Finish();
        Java.Lang.Runtime.GetRuntime()?.Exit(0);
    }
}
