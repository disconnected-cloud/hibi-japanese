using Android.App;
using Android.Content;
using Android.Media;
using Android.OS;
using Android.Speech.Tts;
using Avalonia.Controls;
using Matsubakira.Platform;
using Matsubakira.Services;

namespace Matsubakira.Droid;

/// <summary>Подключает реализации Android к общему коду: звук, микрофон, голос, «Поделиться», ссылки, фоновый плеер.</summary>
static class DroidPlatform
{
    public static void Install()
    {
        Hooks.Playback = () => new DroidPlayback();
        Hooks.Mic = () => new DroidMic();
        var voice = new DroidVoice();
        Hooks.Voice = voice;
        voice.WarmUp();
        Hooks.BackgroundAudio = PlaybackService.Set;
        Hooks.ShareFiles = Share;
        Hooks.ShareText = ShareText;
        Hooks.OpenUrl = OpenUrl;
        Hooks.Restart = Restart;
    }

    static Context Ctx => (Context?)MainActivity.Current ?? Android.App.Application.Context;

    /// <summary>Системное меню «Поделиться»: файлы кладутся в кэш и отдаются через FileProvider (Telegram, галерея, диск).</summary>
    public static void Share(string[] paths, string mime, string? text)
    {
        try
        {
            var ctx = Ctx;
            var dir = new Java.IO.File(ctx.CacheDir, "share");
            dir.Mkdirs();
            var uris = new List<Android.Net.Uri>();
            foreach (var path in paths)
            {
                var dst = new Java.IO.File(dir, System.IO.Path.GetFileName(path));
                if (!string.Equals(dst.AbsolutePath, path, StringComparison.Ordinal)) System.IO.File.Copy(path, dst.AbsolutePath, true);
                uris.Add(AndroidX.Core.Content.FileProvider.GetUriForFile(ctx, ctx.PackageName + ".files", dst)!);
            }
            Intent send;
            if (uris.Count == 1) { send = new Intent(Intent.ActionSend); send.PutExtra(Intent.ExtraStream, uris[0]); }
            else { send = new Intent(Intent.ActionSendMultiple); send.PutParcelableArrayListExtra(Intent.ExtraStream, uris.Cast<Android.OS.IParcelable>().ToList()); }
            send.SetType(mime);
            if (!string.IsNullOrEmpty(text)) send.PutExtra(Intent.ExtraText, text);
            send.AddFlags(ActivityFlags.GrantReadUriPermission);
            Start(Intent.CreateChooser(send, "Поделиться")!);
        }
        catch (Exception e) { CrashReport.Warn("Поделиться", e); Shell.Toast("Не получилось поделиться файлом", "!"); }
    }

    public static void ShareText(string text)
    {
        try
        {
            var send = new Intent(Intent.ActionSend);
            send.SetType("text/plain");
            send.PutExtra(Intent.ExtraText, text);
            Start(Intent.CreateChooser(send, "Отправить пост")!);
        }
        catch (Exception e) { CrashReport.Warn("Поделиться текстом", e); }
    }

    static void Start(Intent i)
    {
        if (MainActivity.Current == null) i.AddFlags(ActivityFlags.NewTask);
        Ctx.StartActivity(i);
    }

    /// <summary>Перезапуск (смена темы, импорт): прогресс на диск, RestartActivity завершит этот процесс и откроет Hibi заново.</summary>
    public static void Restart()
    {
        try
        {
            Services.ProgressStore.Save();
            RestartActivity.Start(Ctx);
        }
        catch (Exception e) { CrashReport.Warn("Перезапуск", e); Shell.Toast("Не получилось перезапустить — закрой и открой Hibi", "!"); }
    }

    public static void OpenUrl(string url)
    {
        try
        {
            Start(new Intent(Intent.ActionView, Android.Net.Uri.Parse(url)));
        }
        catch (Exception e) { CrashReport.Warn("Открытие ссылки", e); }
    }
}

/// <summary>Воспроизведение через AudioTrack: PCM 16 бит моно, весь звук сразу в буфер (фразы короткие), без задержки потока.</summary>
sealed class DroidPlayback : IPlayback
{
    AudioTrack? _t;
    volatile bool _stop;

    public async Task<bool> PlayAsync(float[] x, int rate)
    {
        var pcm = Pcm.ToPcm16(x);
        if (pcm.Length == 0) return false;
        try
        {
            _t = new AudioTrack.Builder()
                .SetAudioAttributes(new AudioAttributes.Builder().SetUsage(AudioUsageKind.Media)!.SetContentType(AudioContentType.Speech)!.Build()!)
                .SetAudioFormat(new AudioFormat.Builder().SetEncoding(Encoding.Pcm16bit)!.SetSampleRate(rate)!.SetChannelMask(ChannelOut.Mono)!.Build()!)
                .SetBufferSizeInBytes(pcm.Length)
                .SetTransferMode(AudioTrackMode.Static)
                .Build();
            _t.Write(pcm, 0, pcm.Length);
            if (AudioPlayer.Muted) _t.SetVolume(0);
            _t.Play();
            int frames = pcm.Length / 2;
            var deadline = DateTime.UtcNow.AddSeconds(frames / (double)rate + 2);
            while (!_stop && _t.PlaybackHeadPosition < frames && DateTime.UtcNow < deadline) await Task.Delay(25);
            return !_stop;
        }
        catch { return false; }
        finally { try { _t?.Stop(); _t?.Release(); } catch { } _t = null; }
    }

    public void Stop() { _stop = true; try { _t?.Pause(); } catch { } }
}

/// <summary>Микрофон через AudioRecord: 16 кГц моно, источник «распознавание речи» (без лишней обработки звука).</summary>
sealed class DroidMic : IMic
{
    AudioRecord? _rec;
    volatile bool _stop;
    public event Action<byte[], int>? Data;
    public event Action<Exception?>? Stopped;

    public void Start()
    {
        if (!MainActivity.EnsureMic())
            throw new InvalidOperationException("Разреши доступ к микрофону в появившемся окне и нажми запись ещё раз.");
        int min = AudioRecord.GetMinBufferSize(16000, ChannelIn.Mono, Encoding.Pcm16bit);
        _rec = new AudioRecord(AudioSource.VoiceRecognition, 16000, ChannelIn.Mono, Encoding.Pcm16bit, Math.Max(min, 16000));
        if (_rec.State != State.Initialized)
            throw new InvalidOperationException("Нет доступа к микрофону. Разреши его: Настройки телефона → Приложения → Hibi → Разрешения.");
        _rec.StartRecording();
        new Thread(() =>
        {
            Exception? err = null;
            try
            {
                var buf = new byte[1280]; // 40 мс
                while (!_stop)
                {
                    int n = _rec.Read(buf, 0, buf.Length);
                    if (n > 0) Data?.Invoke(buf, n);
                    else if (n < 0) break;
                }
            }
            catch (Exception ex) { err = ex; }
            try { _rec.Stop(); _rec.Release(); } catch { }
            Stopped?.Invoke(err);
        }) { IsBackground = true, Name = "mic" }.Start();
    }

    public void Stop() => _stop = true;
    public void Dispose() => Stop();
}

/// <summary>
/// Системный голос Android (Google, Samsung…): японский и русский. Синтез в WAV-файл — общий код кэширует его,
/// и повторно фраза звучит мгновенно. Вызывается из фонового потока озвучки.
/// </summary>
sealed class DroidVoice : IPlatformVoice
{
    TextToSpeech? _tts;
    TaskCompletionSource<bool>? _ready;
    readonly SemaphoreSlim _gate = new(1, 1);

    sealed class InitListener : Java.Lang.Object, TextToSpeech.IOnInitListener
    {
        readonly DroidVoice _v;
        public InitListener(DroidVoice v) => _v = v;
        public void OnInit(OperationResult status) => _v._ready?.TrySetResult(status == OperationResult.Success);
    }

    sealed class DoneListener : UtteranceProgressListener
    {
        readonly Dictionary<string, TaskCompletionSource<bool>> _wait = new();
        public TaskCompletionSource<bool> Expect(string id) { var t = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously); lock (_wait) _wait[id] = t; return t; }
        void Done(string? id, bool ok) { TaskCompletionSource<bool>? t; lock (_wait) { if (id == null || !_wait.Remove(id, out t)) return; } t.TrySetResult(ok); }
        public override void OnStart(string? utteranceId) { }
        public override void OnDone(string? utteranceId) => Done(utteranceId, true);
        [Obsolete] public override void OnError(string? utteranceId) => Done(utteranceId, false);
        public override void OnError(string? utteranceId, TextToSpeechError errorCode) => Done(utteranceId, false);
    }
    readonly DoneListener _done = new();

    readonly object _initLock = new();

    /// <summary>Создать движок (один раз) и дождаться готовности. Ответ движка приходит в главный поток —
    /// поэтому ждать можно только из фонового; из главного — только узнать, готов ли он уже.</summary>
    bool Init(bool wait)
    {
        lock (_initLock)
        {
            if (_tts == null)
            {
                _ready = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                _tts = new TextToSpeech(Android.App.Application.Context, new InitListener(this));
                _tts.SetOnUtteranceProgressListener(_done);
            }
        }
        var t = _ready!.Task;
        if (t.IsCompleted) return t.Result;
        if (!wait || Looper.MyLooper() == Looper.MainLooper) return false;
        return t.Wait(TimeSpan.FromSeconds(8)) && t.Result;
    }

    /// <summary>Запуск движка заранее, в фоне: к первой озвучке он уже готов.</summary>
    public void WarmUp() => Task.Run(() => { Find(true); Find(false); });

    static Java.Util.Locale Loc(bool ja) => ja ? Java.Util.Locale.Japan! : new Java.Util.Locale("ru", "RU");

    public string? Find(bool ja)
    {
        try
        {
            if (!Init(wait: true))
                // главный поток, движок ещё запускается: голос почти всегда есть (Google/Samsung) — проверит сам синтез
                return Looper.MyLooper() == Looper.MainLooper ? (ja ? "Android · японский" : "Android · русский") : null;
            var ok = _tts!.IsLanguageAvailable(Loc(ja)) is LanguageAvailableResult.Available or LanguageAvailableResult.CountryAvailable or LanguageAvailableResult.CountryVarAvailable;
            return ok ? (ja ? "Android · японский" : "Android · русский") : null;
        }
        catch (Exception e) { CrashReport.Warn("Голос Android", e); return null; }
    }

    public byte[]? Speak(bool ja, string text, bool slow)
    {
        _gate.Wait();
        string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"tts-{Guid.NewGuid():N}.wav");
        try
        {
            if (!Init(wait: true)) return null;
            var r = _tts!.SetLanguage(Loc(ja));
            if (r is LanguageAvailableResult.MissingData or LanguageAvailableResult.NotSupported) return null;
            _tts.SetSpeechRate(slow ? 0.7f : ja ? 0.95f : 1.05f);
            var id = Guid.NewGuid().ToString("N");
            var wait = _done.Expect(id);
            _tts.SynthesizeToFile(text, null, new Java.IO.File(path), id);
            if (!wait.Task.Wait(TimeSpan.FromSeconds(15)) || !wait.Task.Result || !System.IO.File.Exists(path)) return null;
            return System.IO.File.ReadAllBytes(path);
        }
        catch (Exception e) { CrashReport.Warn("Голос Android: синтез", e); return null; }
        finally { try { System.IO.File.Delete(path); } catch { } _gate.Release(); }
    }
}
