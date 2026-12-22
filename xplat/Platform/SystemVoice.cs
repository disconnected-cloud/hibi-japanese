using System.IO;

namespace Matsubakira.Platform;

/// <summary>
/// Системный синтез речи — запасной голос, когда VOICEVOX не установлен. Всё офлайн.
/// Голоса SAPI из языкового пакета Windows (японский — Haruka/Ayumi/Ichiro, русский — Irina/Pavel), в т.ч. голоса OneCore.
/// </summary>
public static class SystemVoice
{
    /// <summary>Название японского голоса системы или null, если его нет (результат запоминается).</summary>
    public static string? JaName => _ja ??= Find(Lang.Ja) ?? "";
    public static string? RuName => _ru ??= Find(Lang.Ru) ?? "";
    public static bool HasJa => !string.IsNullOrEmpty(JaName);
    public static bool HasRu => !string.IsNullOrEmpty(RuName);
    static string? _ja, _ru;

    enum Lang { Ja, Ru }

    /// <summary>Японская речь в WAV или null.</summary>
    public static byte[]? SpeakJa(string text, bool slow) => HasJa ? Speak(Lang.Ja, text, slow) : null;
    public static byte[]? SpeakRu(string text) => HasRu ? Speak(Lang.Ru, text, false) : null;

    /// <summary>Как добавить японский голос — для сообщения пользователю.</summary>
    public static string HowToInstallJa =>
        "Японский голос Windows: Параметры → Время и язык → Язык и регион → Добавить язык → Японский (с речевым пакетом). Или установи VOICEVOX в Настройках → Голоса.";

    static string? Find(Lang lang)
    {
        try
        {
            if (Hooks.Voice is { } v) return v.Find(lang == Lang.Ja);
            return Sapi.Find(lang == Lang.Ja ? "411" : "419");
        }
        catch (Exception e) { Services.CrashReport.Warn("Системный голос", e); }
        return null;
    }

    static byte[]? Speak(Lang lang, string text, bool slow)
    {
        try
        {
            if (Hooks.Voice is { } v) return v.Speak(lang == Lang.Ja, text, slow);
            return Sapi.Speak(lang == Lang.Ja ? "411" : "419", text, slow);
        }
        catch (Exception e) { Services.CrashReport.Warn("Системный голос: синтез", e); }
        return null;
    }

    /// <summary>SAPI 5 через COM. Голоса OneCore (их видит «Параметры → Речь») подключаются отдельной категорией.</summary>
    static class Sapi
    {
        const string OneCore = @"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Speech_OneCore\Voices";
        static readonly object Lock = new();

        static dynamic? Token(string lcid)
        {
            var t = Type.GetTypeFromProgID("SAPI.SpVoice");
            if (t == null) return null;
            dynamic voice = Activator.CreateInstance(t)!;
            dynamic list = voice.GetVoices("Language=" + lcid, "");
            if (list.Count > 0) return list.Item(0);
            var ct = Type.GetTypeFromProgID("SAPI.SpObjectTokenCategory");
            if (ct == null) return null;
            dynamic cat = Activator.CreateInstance(ct)!;
            cat.SetId(OneCore, false);
            dynamic more = cat.EnumerateTokens("Language=" + lcid, "");
            return more.Count > 0 ? more.Item(0) : null;
        }

        public static string? Find(string lcid)
        {
            lock (Lock)
            {
                var tok = Token(lcid);
                return tok == null ? null : (string)tok.GetDescription(0);
            }
        }

        public static byte[]? Speak(string lcid, string text, bool slow)
        {
            lock (Lock)
            {
                var tok = Token(lcid);
                if (tok == null) return null;
                var tmp = Path.Combine(Path.GetTempPath(), "kotodama-sapi-" + Guid.NewGuid().ToString("N")[..8] + ".wav");
                try
                {
                    dynamic voice = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpVoice")!)!;
                    voice.Voice = tok;
                    voice.Rate = slow ? -3 : 0;
                    dynamic fmt = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpAudioFormat")!)!;
                    fmt.Type = 22; // SAFT22kHz16BitMono
                    dynamic fs = Activator.CreateInstance(Type.GetTypeFromProgID("SAPI.SpFileStream")!)!;
                    fs.Format = fmt;
                    fs.Open(tmp, 3, false); // SSFMCreateForWrite
                    voice.AudioOutputStream = fs;
                    voice.Speak(System.Security.SecurityElement.Escape(text), 8); // SVSFIsXML: текст экранирован
                    fs.Close();
                    return File.Exists(tmp) ? File.ReadAllBytes(tmp) : null;
                }
                finally { try { File.Delete(tmp); } catch { } } // временный или лишний файл: не удалился сейчас — не мешает работе
            }
        }
    }
}
