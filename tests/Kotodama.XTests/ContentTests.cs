using Matsubakira.Services;
using Matsubakira.Views;

namespace Kotodama.Tests;

/// <summary>Новые материалы: книги, разговорник, юниты курса.</summary>
public class ContentTests
{
    [Fact]
    public void BooksHaveChaptersWithAnswerInOptions()
    {
        var books = ReaderPage.Texts.Where(t => t.Book != null).GroupBy(t => t.Book).ToList();
        Assert.True(books.Count >= 3);
        foreach (var t in ReaderPage.Texts)
        {
            Assert.NotEmpty(t.Sentences);
            foreach (var (q, a, opts) in t.Questions) Assert.Contains(a, opts);
        }
    }

    [Fact]
    public void PhrasebookLessonsAreComplete()
    {
        Assert.True(Db.SpeechLessons.Length >= 16);
        foreach (var l in Db.SpeechLessons)
            foreach (var p in l.Items)
            {
                Assert.False(string.IsNullOrWhiteSpace(p.Kana), p.Jp);
                Assert.DoesNotContain(p.Romaji, c => c >= 'ぁ' && c <= 'ヶ'); // всё переведено в латиницу
            }
    }

    [Fact]
    public void CourseStepsPointToExistingLessons()
    {
        foreach (var u in Db.Course)
            foreach (var s in u.Steps.Where(s => s.T == "speech"))
                Assert.InRange(s.Id, 1, Db.SpeechLessons.Length);
    }

    [Fact]
    public void VoiceCleanupNormalizesWithoutClicks()
    {
        // тихий тон 200 Гц с постоянным смещением и резким началом
        var x = Enumerable.Range(0, 24000).Select(i => (float)(0.2 + 0.3 * Math.Sin(i * 2 * Math.PI * 200 / 24000))).ToArray();
        var (y, rate) = Matsubakira.Platform.Pcm.Decode(Voicevox.Clean(Matsubakira.Platform.Pcm.ToWav(x, 24000)), true);
        Assert.Equal(24000, rate);
        Assert.Equal(x.Length, y.Length);
        Assert.InRange(y.Max(Math.Abs), 0.6f, 0.86f);          // громкость выровнена, без перегруза
        Assert.True(Math.Abs(y[0]) < 0.01 && Math.Abs(y[^1]) < 0.01); // плавные края — без щелчков
        Assert.True(Math.Abs(y.Skip(4000).Average()) < 0.05);  // постоянная составляющая убрана
    }

    // корень репозитория — от исходника теста (сборка может лежать вне репо)
    static string RepoRoot => FindRoot();

    static string FindRoot([System.Runtime.CompilerServices.CallerFilePath] string src = "")
    {
        {
            var d = new DirectoryInfo(Path.GetDirectoryName(src)!);
            while (d != null && !Directory.Exists(Path.Combine(d.FullName, "Assets", "emoji"))) d = d.Parent;
            return d!.FullName;
        }
    }

    [Fact]
    public void JapanArticlesAreComplete()
    {
        Assert.True(JapanPage.All.Length >= 12);
        foreach (var a in JapanPage.All)
        {
            Assert.NotEmpty(a.Sections);
            Assert.True(a.Words.Length >= 5, a.Id);
            Assert.True(File.Exists(Path.Combine(RepoRoot, "Assets", "emoji", a.Emoji + ".png")), a.Emoji);
            foreach (var (q, ans, opts) in a.Quiz) Assert.Contains(ans, opts);
        }
    }
}

public class DictSizeTests
{
    [Fact]
    public async Task DictionaryLoadsFastAndBig()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        await Matsubakira.Services.JDict.LoadAsync();
        Assert.True(Matsubakira.Services.JDict.Count > 200_000);
        Assert.True(sw.ElapsedMilliseconds < 4000, $"загрузка {sw.ElapsedMilliseconds} мс");
        // русские статьи — первыми в выдаче
        var r = Matsubakira.Services.JDict.Search("собака", 5);
        Assert.Contains(r, e => e.Kana == "いぬ");
        Assert.NotNull(Matsubakira.Services.JDict.Lookup("猫"));
    }

    [Theory]
    [InlineData("行きました。", "行く", 5)]
    [InlineData("行って見る", "行く", 3)]
    [InlineData("食べませんでした", "食べる", 8)]
    [InlineData("美味しかったです", "美味しい", 6)]
    [InlineData("優しくて", "優しい", 4)]
    [InlineData("行きたいと", "行く", 4)]
    [InlineData("読んだ本", "読む", 3)]
    [InlineData("学生です", "学生", 2)]
    public async Task OwnTextFindsDictionaryForm(string text, string lemma, int len)
    {
        // «Свой текст»: изменённая форма — одно слово в словарной форме, а не кандзи + хвост каны
        await Matsubakira.Services.JDict.LoadAsync();
        var (l, e, form) = Matsubakira.Services.JDict.LongestLemma(text, 0);
        Assert.NotNull(e);
        Assert.Equal(lemma, form);
        Assert.Equal(len, l);
    }
}


public class AudioExportTests
{
    [Fact]
    public void Mp3EncoderWorks()
    {
        // аудиоурок: Windows кодирует MP3 (Media Foundation); секунда тона → файл MP3 с заголовком ID3/кадром
        var x = Enumerable.Range(0, 24000).Select(i => (float)Math.Sin(i * 2 * Math.PI * 440 / 24000) * 0.3f).ToArray();
        var path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "kotodama-test.mp3");
        var enc = typeof(Matsubakira.Services.AudioExport).GetMethod("Encode", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static)!;
        var saved = (string)enc.Invoke(null, new object[] { Matsubakira.Platform.Pcm.ToWav(x, 24000), path })!;
        Assert.EndsWith(".mp3", saved);
        var b = System.IO.File.ReadAllBytes(saved);
        Assert.True(b.Length > 2000);
        Assert.True((b[0] == 'I' && b[1] == 'D' && b[2] == '3') || (b[0] == 0xFF && (b[1] & 0xE0) == 0xE0));
        System.IO.File.Delete(saved);
    }
}

public class TgShortPostCoverageTests
{
    [Fact]
    public void EveryShortPostCoversTheUnit()
    {
        // короткий пост (подпись к альбому) — про весь юнит: все ряды каны, правило из каждого урока грамматики,
        // «Проверь себя» и строка «В юните»; и всё это в пределах подписи Telegram
        foreach (var u in Matsubakira.Services.Db.Course)
        {
            var o = new Matsubakira.Services.TgPostOptions { Format = "text" };
            var text = Matsubakira.Services.TgPost.Render(u, o)[0];
            Assert.True(text.Length <= Matsubakira.Services.TgPost.CaptionLimit, $"юнит {u.Num}: {text.Length} знаков");
            Assert.Contains("Проверь себя", text);
            Assert.Contains("В юните", text);
            var grammar = u.Steps.Where(s => s.T == "grammar").Select(s => Matsubakira.Services.Db.Grammar[s.Id - 1]).ToList();
            if (grammar.Count is 2 or 3 && !text.Contains("Новые слова"))
                foreach (var g in grammar) Assert.True(g.Points.Length == 0 || text.Contains(g.Points[0].Pattern.Split('—')[0].Trim()), $"юнит {u.Num}: нет правила урока «{g.Title}»");
        }
    }
}

public class PreviewBrowserTests
{
    [Fact]
    public void PinterestThumbnailUpgradesToFullSize()
    {
        // «Скачать картинку»: из уменьшенной копии Pinterest — сначала оригинал, потом 736x, потом как есть
        var c = Matsubakira.Views.PreviewBrowser.Candidates("https://i.pinimg.com/236x/ab/cd/ef/abcdef.jpg").ToList();
        Assert.Equal(new[] { "https://i.pinimg.com/originals/ab/cd/ef/abcdef.jpg", "https://i.pinimg.com/736x/ab/cd/ef/abcdef.jpg", "https://i.pinimg.com/236x/ab/cd/ef/abcdef.jpg" }, c);
        Assert.Single(Matsubakira.Views.PreviewBrowser.Candidates("https://example.com/a.png"));
    }
}
