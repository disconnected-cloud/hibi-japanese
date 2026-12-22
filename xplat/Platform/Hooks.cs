namespace Matsubakira.Platform;

/// <summary>
/// Реализации платформы, которые подставляет телефонная сборка (android/MainActivity): звук, микрофон, системный голос.
/// На компьютере все пусты — работают NAudio и SAPI.
/// </summary>
public static class Hooks
{
    public static Func<IPlayback>? Playback;
    public static Func<IMic>? Mic;
    public static IPlatformVoice? Voice;
    /// <summary>Аудиоплеер начал или перестал играть — телефон держит службу, чтобы звук шёл при выключенном экране.</summary>
    public static Action<bool>? BackgroundAudio;
    /// <summary>Поделиться файлами (обложка, таблица слов, MP3) через системное меню телефона: пути, MIME-тип, подпись.</summary>
    public static Action<string[], string, string?>? ShareFiles;
    /// <summary>Поделиться текстом (пост для канала) — откроется выбор приложения, например Telegram.</summary>
    public static Action<string>? ShareText;
    /// <summary>Перезапустить приложение (смена темы, цвета).</summary>
    public static Action? Restart;
    /// <summary>Открыть ссылку в браузере телефона.</summary>
    public static Action<string>? OpenUrl;
}

/// <summary>Системный синтез речи платформы: Find — название голоса или null, Speak — WAV или null.</summary>
public interface IPlatformVoice
{
    string? Find(bool ja);
    byte[]? Speak(bool ja, string text, bool slow);
}
