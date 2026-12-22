using Android.App;
using Android.Content;
using Avalonia.Controls;

namespace Matsubakira.Services;

/// <summary>Телефон: вместо значка в трее — уведомления Android (слово дня, напоминание о повторении).</summary>
public static class Tray
{
    const string Channel = "hibi";
    static int _id = 1;

    public static bool Available => true;
    public static void Init(Window w) { }
    public static void SetIcon(byte[] png, int due) { }
    public static void ShowWindow() { }
    public static void Remove() { }

    public static void Notify(string title, string text, string? clickTarget = null, bool force = false)
    {
        if (!force && !ProgressStore.P.Reminders) return;
        try
        {
            var ctx = Android.App.Application.Context;
            if (ctx.GetSystemService(Context.NotificationService) is not NotificationManager nm) return;
            if (nm.GetNotificationChannel(Channel) == null)
                nm.CreateNotificationChannel(new NotificationChannel(Channel, "Слово дня и напоминания", NotificationImportance.Default));
            var open = ctx.PackageManager?.GetLaunchIntentForPackage(ctx.PackageName!);
            var pi = open == null ? null : PendingIntent.GetActivity(ctx, 0, open, PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);
            var b = new Notification.Builder(ctx, Channel);
            b.SetContentTitle(title).SetContentText(text).SetStyle(new Notification.BigTextStyle().BigText(text))
             .SetSmallIcon(Resource.Mipmap.ic_launcher_foreground).SetAutoCancel(true);
            if (pi != null) b.SetContentIntent(pi);
            nm.Notify(_id++, b.Build());
        }
        catch (Exception e) { CrashReport.Warn("Уведомление", e); }
    }

    /// <summary>Раз в минуту, пока приложение открыто: слово дня по расписанию.</summary>
    public static void Tick() => WordOfDay.Tick();
}
