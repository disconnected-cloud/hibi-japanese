using Matsubakira.Services;
using Matsubakira.Views;

namespace Kotodama.Tests;

/// <summary>Всплывающий словарь: выделенный текст → слова в словарной форме, без частиц, служебных слов и повторов.</summary>
public class PopupDictTests
{
    public PopupDictTests() => JDict.LoadAsync().Wait();

    static string Forms(string text) => string.Join(" ", QuickDict.Words(text).Select(w => w.E.Jp));

    [Theory]
    [InlineData("日本語を勉強しています", "日本語 勉強")]                     // しています — служебное, не 子弟
    [InlineData("コーヒーはとても美味しかったです。", "コーヒー とても 美味しい")] // не «はと» (голубь)
    [InlineData("昨日、友達と新しいカフェに行きました。", "昨日 友達 新しい カフェ 行く")]
    [InlineData("これは私の本です", "私 本")]
    [InlineData("猫が好き。猫！", "猫 好き")]                                  // повтор — одной строчкой
    public void SplitsIntoDictionaryWords(string text, string expected) => Assert.Equal(expected, Forms(text));

    [Fact]
    public void KeepsSurfaceReadingAndTranslation()
    {
        var w = QuickDict.Words("食べたい").Single();
        Assert.Equal("食べたい", w.Surface);
        Assert.Equal("たべる", w.E.Kana);
        Assert.Contains("есть", w.Ru);
    }

    [Theory]
    [InlineData("")]
    [InlineData("Hello world")]
    [InlineData("Привет, мир")]
    public void NoJapaneseNoWords(string text)
    {
        Assert.False(QuickDict.HasJapanese(text));
        Assert.Empty(QuickDict.Words(text));
    }

    [Fact]
    public void LongTextIsCapped() =>
        Assert.True(QuickDict.Words(string.Concat(Enumerable.Repeat("猫と犬と鳥と魚と馬と牛と羊と豚と虎と熊と象と鹿と", 10))).Count <= 40);

    // ─────────── Ctrl+клик: одно слово под щелчком ───────────

    static QuickDict.WordHit? Click(string text, string on) => QuickDict.At(text, text.IndexOf(on, StringComparison.Ordinal));

    [Theory]
    [InlineData("今日は行きませんでした。", "行", "行く", "идти")]
    [InlineData("今日は行きませんでした。", "せ", "行く", "идти")]          // щелчок по хвостику слова
    [InlineData("今日は寒いですね。", "今", "今日", "сегодня")]             // не «здравствуйте»
    [InlineData("彼の本です。", "彼", "彼", "он")]                          // не «вон то»
    [InlineData("写真を撮りました。", "撮", "撮る", "фотографировать")]
    [InlineData("雨が降っています。", "降", "降る", "идти")]
    [InlineData("春になると、桜が咲きます。", "なる", "なる", "становиться")]  // не «водоворот»
    [InlineData("靴をはいてください。", "はいて", "履く", "надевать")]        // не «входить»
    [InlineData("母は子供に野菜を食べさせました。", "食", "食べる", "есть")]
    [InlineData("すみません。", "すみ", "すみません", "извините")]             // не «жить» (住む)
    [InlineData("袋はいりません。", "いり", "要る", "не нужно")]               // не «быть» (いる)
    [InlineData("練習しなかったわりにはうまくいった。", "うまく", "うまくいく", "получаться")]
    [InlineData("どうやって行きますか。", "どう", "どうやって", "как")]
    [InlineData("東京に住みます。", "住", "住む", "жить")]                     // а настоящее «жить» на месте
    [InlineData("Схема: 私は学生です — «я студент».", "学", "学生", "студент")] // японское посреди русского объяснения
    public void ClickFindsWord(string text, string on, string word, string ru)
    {
        var h = Click(text, on);
        Assert.Equal(word, h?.Word?.E.Jp);
        Assert.Contains(ru, h!.Word!.Ru);
    }

    [Theory]
    [InlineData("私は学生です。", "は", "О ком")]                            // пояснение частицы — из шпаргалки
    [InlineData("私は学生です。", "です", "вежлив")]
    [InlineData("この店は安いです。", "この", "Этот")]                       // не «бац»
    [InlineData("猫のほうが好きです。", "ほう", "скорее")]                   // не «японская живопись»
    [InlineData("部屋に猫がいます。", "います", "находиться")]
    [InlineData("忘れてしまった。", "しまった", "увы")]
    [InlineData("田中さんが来ました。", "田", "Фамилия")]
    public void ClickOnSmallWordGivesPlainNote(string text, string on, string note)
    {
        var h = Click(text, on);
        Assert.Null(h?.Word);
        Assert.Contains(note, h!.Note, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData("私は学生です — «я студент»", "студент")]
    [InlineData("本、水", "、")]
    public void ClickOnRussianOrPunctuationIsIgnored(string text, string on) => Assert.Null(Click(text, on));

    [Fact]
    public void ClickOutsideTextIsIgnored() { Assert.Null(QuickDict.At("本", 5)); Assert.Null(QuickDict.At("", 0)); }

    /// <summary>Во всех примерах курса и грамматики щелчок по любому японскому знаку что-то объясняет.</summary>
    [Fact]
    public void EveryExampleIsClickable()
    {
        var all = Db.Course.SelectMany(u => u.Examples).Concat(Db.Grammar.SelectMany(g => g.Points).SelectMany(p => p.Examples)).Select(e => e.Jp).Distinct();
        var empty = all.SelectMany(jp => Enumerable.Range(0, jp.Length).Where(i => PhraseScan.Letter(jp[i])).Select(i => (jp, hit: QuickDict.At(jp, i))))
            .Where(x => x.hit is not ({ Word: not null } or { Note: not null })).Select(x => $"{x.hit?.Surface} ← {x.jp}").Distinct().ToList();
        Assert.True(empty.Count <= 3, string.Join("\n", empty)); // имена вроде アンナ
    }
}
