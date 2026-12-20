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
}
