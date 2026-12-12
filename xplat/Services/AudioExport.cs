using System.IO;
using Matsubakira.Platform;
using Matsubakira.Views;

namespace Matsubakira.Services;

/// <summary>
/// Аудиоурок одним файлом: очередь плеера с его настройками (японский — пауза — перевод — ещё раз японский)
/// склеивается в MP3 для телефона или прогулки. Кодирует MP3 сама Windows (Media Foundation); если её кодека нет
/// (Windows N без пакета мультимедиа) — сохраняем WAV.
/// </summary>
public static class AudioExport
{
    const int Rate = 24000;

    public static async Task<string> SaveAsync(IReadOnlyList<Player.Track> list, string path, IProgress<(int done, int total)> progress, CancellationToken ct)
    {
        var all = new List<float>(Rate * 60 * 5);
        void Silence(double sec) => all.AddRange(new float[(int)(Rate * sec)]);
        async Task<bool> Add(Task<string?> voice)
        {
            if (await voice is not { } file) return false;
            var (x, rate) = Pcm.Decode(file);
            all.AddRange(rate == Rate ? x : Pcm.Resample(x, rate, Rate));
            return true;
        }
        Silence(0.5);
        for (int i = 0; i < list.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            var t = list[i];
            if (Player.RuFirst)
            {
                if (Player.RuVoice && await Add(Tts.GetRuAsync(t.Ru))) Silence(Player.Pause);
                if (!await Add(Tts.GetAsync(t.Jp))) throw new InvalidOperationException(Tts.LastError ?? "Нет японского голоса");
            }
            else
            {
                if (!await Add(Tts.GetAsync(t.Jp))) throw new InvalidOperationException(Tts.LastError ?? "Нет японского голоса");
                Silence(Player.Pause);
                if (Player.RuVoice) await Add(Tts.GetRuAsync(t.Ru));
            }
            if (Player.Twice) { Silence(0.6); await Add(Tts.GetAsync(t.Jp)); }
            Silence(1.5);
            progress.Report((i + 1, list.Count));
        }
        var wav = Pcm.ToWav(all.ToArray(), Rate);
        return await Task.Run(() => Encode(wav, path));
    }

    /// <summary>Путь сохранённого файла: MP3, а без кодека Windows — рядом WAV.</summary>
    static string Encode(byte[] wav, string path)
    {
        try
        {
            NAudio.MediaFoundation.MediaFoundationApi.Startup();
            using var reader = new NAudio.Wave.WaveFileReader(new MemoryStream(wav));
            NAudio.Wave.MediaFoundationEncoder.EncodeToMp3(reader, path, 96000);
            return path;
        }
        catch (Exception e)
        {
            CrashReport.Warn("Аудиоурок: MP3", e);
            var wavPath = Path.ChangeExtension(path, ".wav");
            File.WriteAllBytes(wavPath, wav);
            return wavPath;
        }
    }
}
