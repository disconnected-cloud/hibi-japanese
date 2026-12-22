using Android;
using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using Avalonia;
using Avalonia.Android;
using Avalonia.Threading;
using Matsubakira.Services;

namespace Matsubakira.Droid;

[Activity(Label = "Hibi", Theme = "@style/HibiTheme", Icon = "@mipmap/ic_launcher", RoundIcon = "@mipmap/ic_launcher", MainLauncher = true, Exported = true,
    LaunchMode = LaunchMode.SingleTask,
    ConfigurationChanges = ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.SmallestScreenSize | ConfigChanges.ScreenLayout | ConfigChanges.UiMode | ConfigChanges.Keyboard | ConfigChanges.KeyboardHidden | ConfigChanges.Density,
    WindowSoftInputMode = Android.Views.SoftInput.AdjustResize, ScreenOrientation = ScreenOrientation.Portrait)]
// файл прогресса с компьютера (hibi-2026-12-13.json): «Открыть с помощью» и «Поделиться» в Telegram, проводнике, Диске —
// только для JSON: Hibi не предлагается для фото и прочих файлов (имя и содержимое ещё проверяются в OpenFile)
[IntentFilter(new[] { Intent.ActionView }, Categories = new[] { Intent.CategoryDefault, Intent.CategoryBrowsable },
    DataSchemes = new[] { "content", "file" }, DataMimeTypes = new[] { "application/json", "text/json" })]
[IntentFilter(new[] { Intent.ActionSend }, Categories = new[] { Intent.CategoryDefault }, DataMimeTypes = new[] { "application/json", "text/json" })]
public class MainActivity : AvaloniaMainActivity<App>
{
    public static MainActivity? Current { get; private set; }

    protected override AppBuilder CustomizeAppBuilder(AppBuilder builder)
    {
        DroidPlatform.Install();
        if (!ProgressStore.IsLoaded) ProgressStore.Load();
        return App.WithFonts(base.CustomizeAppBuilder(builder));
    }

    protected override void OnCreate(Bundle? savedInstanceState)
    {
        Current = this;
#if DEBUG
        // проверка в эмуляторе: adb shell am start -n …/crc….MainActivity --es args "--page kana"
        if (Intent?.GetStringExtra("args") is { Length: > 0 } a)
        {
            Phone.PhoneDebug.Args = a.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            Platform.AudioPlayer.Muted = true;
            ProgressStore.ReadOnly = true;
        }
#endif
        base.OnCreate(savedInstanceState);
        // после пересоздания экрана (поворот, выгрузка в фоне) тот же intent уже обработан
        if (savedInstanceState == null) OpenFile(Intent);
    }

    protected override void OnNewIntent(Intent? intent)
    {
        base.OnNewIntent(intent);
        OpenFile(intent);
    }

    /// <summary>Открыли файл через Hibi: читаем его (доступ к content:// есть, пока жив этот intent) и предлагаем импорт.</summary>
    void OpenFile(Intent? intent)
    {
        var uri = intent?.Action switch
        {
            Intent.ActionView => intent.Data,
            Intent.ActionSend => intent.GetParcelableExtra(Intent.ExtraStream) as Android.Net.Uri,
            _ => null,
        };
        if (uri == null || ContentResolver is not { } cr) return;
        intent!.SetAction(null); // не открывать повторно при возврате в приложение
        Task.Run(() =>
        {
            string? name = null;
            byte[]? bytes = null;
            try
            {
                using (var c = cr.Query(uri, new[] { Android.Provider.OpenableColumns.DisplayName }, null, null, null))
                    if (c != null && c.MoveToFirst() && !c.IsNull(0)) name = c.GetString(0);
            }
            catch { } // имя только для вопроса и проверки расширения — без него тоже можно
            if (!Matsubakira.Views.SettingsPage.IsJsonName(name))
            {
                Dispatcher.UIThread.Post(() => WhenShellReady(() => Shell.Toast($"Hibi открывает только файл прогресса .json, а это «{name}»", "!")));
                return;
            }
            try
            {
                using var src = cr.OpenInputStream(uri) ?? throw new IOException("файл недоступен");
                using var ms = new MemoryStream();
                var buf = new byte[81920];
                for (int n; (n = src.Read(buf, 0, buf.Length)) > 0;)
                {
                    ms.Write(buf, 0, n);
                    if (ms.Length > 64 << 20) throw new IOException("файл слишком большой для прогресса Hibi");
                }
                bytes = ms.ToArray();
            }
            catch (Exception e) { CrashReport.Warn("Открытие файла", e); }
            Dispatcher.UIThread.Post(() => WhenShellReady(() =>
            {
                if (bytes == null) Shell.Toast("Не удалось прочитать файл", "!");
                else _ = Matsubakira.Views.SettingsPage.ImportBytes(bytes, name ?? uri.LastPathSegment, ask: true);
            }));
        });
    }

    /// <summary>Холодный запуск файлом: ждём, пока оболочка построится и покажет главную (иначе вопрос закроется ею).</summary>
    static void WhenShellReady(Action a, int tries = 0)
    {
        if (Shell.Main is { IsLoaded: true }) DispatcherTimer.RunOnce(a, TimeSpan.FromMilliseconds(tries == 0 ? 1 : 900));
        else if (tries < 80) DispatcherTimer.RunOnce(() => WhenShellReady(a, tries + 1), TimeSpan.FromMilliseconds(250));
    }

    protected override void OnResume()
    {
        base.OnResume();
        // уведомления (слово дня, напоминание) — один раз, после знакомства с приложением, а не при первом запуске
        var f = ProgressStore.P.Flags;
        if (Build.VERSION.SdkInt >= BuildVersionCodes.Tiramisu && f.Contains("onboarded") && f.Add("asked-notif")
            && CheckSelfPermission(Manifest.Permission.PostNotifications) != Permission.Granted)
            RequestPermissions(new[] { Manifest.Permission.PostNotifications }, 2);
    }

    /// <summary>Есть ли доступ к микрофону; если нет — показывает системный запрос.</summary>
    public static bool EnsureMic()
    {
        var a = Current;
        if (a == null || a.CheckSelfPermission(Manifest.Permission.RecordAudio) == Permission.Granted) return true;
        a.RunOnUiThread(() => a.RequestPermissions(new[] { Manifest.Permission.RecordAudio }, 1));
        return false;
    }

    protected override void OnPause()
    {
        // телефон может выгрузить приложение в фоне в любой момент — прогресс на диск сразу
        ProgressStore.Save();
        ReminderReceiver.Schedule();
        base.OnPause();
    }

    public override void OnTrimMemory(TrimMemory level)
    {
        base.OnTrimMemory(level);
        // свернули и памяти мало: отдаём кэш картинок и собранный мусор
        if (level >= TrimMemory.UiHidden) GC.Collect(1, GCCollectionMode.Optimized, false);
    }
}
