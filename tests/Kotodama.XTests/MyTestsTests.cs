using System.Text.Json;
using Matsubakira.Services;

namespace Kotodama.Tests;

/// <summary>«Мои тесты»: поиск слова по вводу, разбор вставленного списка, проверка ответов, хранение и синхронизация.</summary>
[Collection("progress-file")]
public class MyTestsTests : IDisposable
{
    readonly Progress _saved = ProgressStore.P;

    public MyTestsTests()
    {
        JDict.LoadAsync().Wait();
        typeof(ProgressStore).GetProperty("P")!.SetValue(null, new Progress());
    }

    public void Dispose() => typeof(ProgressStore).GetProperty("P")!.SetValue(null, _saved);

    static TestWord W(string jp, string kana, string ru) => new() { Jp = jp, Kana = kana, Ru = ru };

    [Theory]
    [InlineData("neko", "猫", "ねこ")]       // ромадзи → кана → словарь
    [InlineData("ねこ", "猫", "ねこ")]
    [InlineData("猫", "猫", "ねこ")]
    [InlineData("taberu", "食べる", "たべる")]
    [InlineData("кошка", "猫", "ねこ")]         // по-русски — тоже из словаря
    public void LookupFillsWritingReadingAndTranslation(string input, string jp, string kana)
    {
        var c = MyTests.Candidates(input);
        Assert.NotEmpty(c);
        Assert.Contains(c, x => x.Jp == jp && x.Kana == kana && x.Ru.Length > 0);
        if (input != "кошка") Assert.Equal(jp, c[0].Jp); // по-русски первым может оказаться синоним
    }

    [Fact]
    public void CourseTranslationWinsOverDictionaryGloss()
    {
        var cw = Db.Words.First(w => w.Jp == "猫");
        var c = MyTests.Candidates("ねこ")[0];
        Assert.True(c.Course);
        Assert.Equal(cw.Ru, c.Ru);
    }

    [Fact]
    public void SeveralCandidatesForHomophones()
    {
        var c = MyTests.Candidates("hashi");
        Assert.True(c.Count >= 3);
        Assert.Contains(c, x => x.Jp == "橋");
        Assert.Contains(c, x => x.Jp == "箸");
        Assert.Equal(c.Count, c.Select(x => x.Jp + x.Kana).Distinct().Count()); // без повторов
    }

    [Fact]
    public void EnglishFallbackIsMarkedAndUnprefixed()
    {
        // в словаре есть статьи только с английским переводом — у варианта нет служебного «англ.: »
        var eng = MyTests.Candidates("アプリケーションソフト", 10).Concat(MyTests.Candidates("ゲーマー", 10)).FirstOrDefault(x => x.Eng);
        if (eng == null) return; // словарь обновился и перевели — проверять нечего
        Assert.DoesNotContain("англ.:", eng.Ru);
    }

    [Theory]
    [InlineData("猫 — кошечка", "猫", "кошечка")]
    [InlineData("neko; кот", "猫", "кот")]
    [InlineData("ねこ\tкиса", "猫", "киса")]
    [InlineData("3. 犬", "犬", null)]
    [InlineData("  - taberu  ", "食べる", null)]
    public void PastedLineGivesWordAndOptionalTranslation(string line, string jp, string? ru)
    {
        var w = MyTests.FromLine(line);
        Assert.NotNull(w);
        Assert.Equal(jp, w!.Jp);
        if (ru != null) Assert.Equal(ru, w.Ru);
        else Assert.NotEmpty(w.Ru);
    }

    [Fact]
    public void UnknownWordIsAddedAsTyped()
    {
        var w = MyTests.FromLine("zzqyx");
        Assert.NotNull(w);
        Assert.Equal("", w!.Ru);
        Assert.Null(MyTests.FromLine("   "));
    }

    [Fact]
    public void AddLinesSkipsDuplicatesAndBlankLines()
    {
        var t = MyTests.Create("Тест");
        int n = MyTests.AddLines(t, "猫\nneko\n\nいぬ\r\n犬 — пёс\n");
        Assert.Equal(2, n);
        Assert.Equal(new[] { "猫", "犬" }, t.Words.Select(w => w.Jp));
        Assert.False(MyTests.Add(t, W("猫", "ネコ", "кот"))); // то же слово, чтение катаканой
    }

    [Theory]
    [InlineData("кошка", false, true)]
    [InlineData("Кошка ", false, true)]
    [InlineData("кот", false, true)]
    [InlineData("кошкa", false, true)]     // латинская «a» — одна опечатка в длинном слове
    [InlineData("собака", false, false)]
    [InlineData("ねこ", true, true)]
    [InlineData("ネコ", true, true)]
    [InlineData("neko", true, true)]
    [InlineData("猫", true, true)]
    [InlineData("inu", true, false)]
    public void TypedAnswerCheck(string typed, bool toJp, bool ok) =>
        Assert.Equal(ok, MyTests.Check(W("猫", "ねこ", "кошка, кот (животное)"), typed, toJp));

    [Theory]
    [InlineData("toukyou")]
    [InlineData("tokyo")]
    [InlineData("tōkyō")]
    [InlineData("とうきょう")]
    public void LongVowelsDoNotMatter(string typed) => Assert.True(MyTests.Check(W("東京", "とうきょう", "Токио"), typed, true));

    [Fact]
    public void ChoiceOptionsFallBackToCourseWords()
    {
        var t = MyTests.Create();
        MyTests.Add(t, W("猫", "ねこ", "кошка"));
        MyTests.Add(t, W("犬", "いぬ", "собака"));
        var opts = MyTests.Options(t, t.Words[0], reverse: false);
        Assert.Equal(4, opts.Count);
        Assert.Contains(t.Words[0], opts);
        Assert.Equal(4, opts.Select(o => o.Ru).Distinct().Count());
        var rev = MyTests.Options(t, t.Words[1], reverse: true);
        Assert.Equal(4, rev.Select(o => o.Jp).Distinct().Count());
    }

    [Fact]
    public void FrontFollowsDisplayMode()
    {
        var w = W("猫", "ねこ", "кошка");
        Assert.Equal("猫", MyTests.Front(w, "kanji"));
        Assert.Equal("ねこ", MyTests.Front(w, "kana"));
        Assert.Equal("ありがとう", MyTests.Front(W("ありがとう", "ありがとう", "спасибо"), "kanji"));
    }

    [Fact]
    public void CreateDuplicateDeleteAndUniqueNames()
    {
        var a = MyTests.Create();
        var b = MyTests.Create();
        Assert.NotEqual(a.Name, b.Name);
        MyTests.Add(a, W("猫", "ねこ", "кошка"));
        var c = MyTests.Duplicate(a);
        Assert.NotEqual(a.Id, c.Id);
        Assert.Single(c.Words);
        Assert.NotSame(a.Words[0], c.Words[0]); // копия не делит слова с оригиналом
        MyTests.Delete(a);
        Assert.DoesNotContain(a, MyTests.All);
        Assert.Contains(MyTests.DeletedFlag + a.Id, ProgressStore.P.Flags);
    }

    [Fact]
    public void TestsSurviveSaveAndLoadRoundTrip()
    {
        var t = MyTests.Create("Песня");
        t.Show = "ruby"; t.Mode = "type"; t.Reverse = true;
        MyTests.Add(t, W("友達", "ともだち", "друг"));
        var p = JsonSerializer.Deserialize(ProgressStore.Serialize(), ProgressJson.Default.Progress)!;
        ProgressStore.Normalize(p);
        var back = Assert.Single(p.MyTests);
        Assert.Equal(("Песня", "ruby", "type", true), (back.Name, back.Show, back.Mode, back.Reverse));
        Assert.Equal("друг", back.Words[0].Ru);
    }

    [Fact]
    public void NormalizeRepairsBrokenTests()
    {
        var p = JsonSerializer.Deserialize("{\"MyTests\":[null,{\"Name\":\"x\",\"Show\":\"zzz\",\"Words\":[null,{\"Jp\":\"猫\"},{\"Jp\":\"\"}]}]}", ProgressJson.Default.Progress)!;
        ProgressStore.Normalize(p);
        var t = Assert.Single(p.MyTests);
        Assert.NotEmpty(t.Id);
        Assert.Equal("kanji", t.Show);
        var w = Assert.Single(t.Words);
        Assert.Equal("", w.Ru);
        p = JsonSerializer.Deserialize("{\"MyTests\":null}", ProgressJson.Default.Progress)!;
        ProgressStore.Normalize(p);
        Assert.Empty(p.MyTests);
    }

    [Fact]
    public void AddToCardsUsesCourseCardOrCustomWord()
    {
        var t = MyTests.Create();
        MyTests.Add(t, W("猫", "ねこ", "кошка"));
        MyTests.Add(t, W("鬱陶しい", "うっとうしい", "надоедливый"));
        Assert.Equal(2, MyTests.AddToCards(t));
        Assert.Contains(Db.Words.First(w => w.Jp == "猫").Id, ProgressStore.P.Cards.Keys);
        Assert.Contains(ProgressStore.P.CustomWords, c => c[0] == "鬱陶しい" && c[2] == "надоедливый");
        Assert.Equal(0, MyTests.AddToCards(t)); // второй раз — уже в карточках
    }

    [Fact]
    public void SyncKeepsNewestEditAndHonoursDeletes()
    {
        var a = new Progress(); var b = new Progress();
        a.MyTests.Add(new UserTest { Id = "t1", Name = "старое", Updated = new DateTime(2026, 1, 1) });
        b.MyTests.Add(new UserTest { Id = "t1", Name = "новое", Updated = new DateTime(2026, 2, 1) });
        b.MyTests.Add(new UserTest { Id = "t2", Name = "с другого компьютера" });
        a.MyTests.Add(new UserTest { Id = "t3", Name = "удалён там" });
        b.Flags.Add(MyTests.DeletedFlag + "t3");
        Sync.Merge(a, b);
        Assert.Equal("новое", a.MyTests.Single(t => t.Id == "t1").Name);
        Assert.Contains(a.MyTests, t => t.Id == "t2");
        Assert.DoesNotContain(a.MyTests, t => t.Id == "t3");
    }
}
