using System.Text.RegularExpressions;

namespace Matsubakira.Services;

/// <summary>
/// Простые правила для частых ошибок новичков — работают мгновенно и надёжно, даже когда
/// маленькая языковая модель ошибку не замечает: время глагола при «вчера/завтра», «ますでした», «じゃありますか».
/// </summary>
public static class GrammarRules
{
    static readonly string[] Past = { "きのう", "昨日", "先週", "せんしゅう", "去年", "きょねん", "先月", "せんげつ", "おととい", "さっき" };
    /// <summary>な-прилагательные, которые кончаются на い: прошедшее время у них «でした», а не «かったです».</summary>
    static readonly string[] NaAdjI = { "きれい", "綺麗", "奇麗", "きらい", "嫌い", "だいきらい", "大嫌い", "ゆうめい", "有名", "とくい", "得意", "しつれい", "失礼", "ていねい", "丁寧", "あいまい", "曖昧", "さいわい", "幸い" };
    static readonly string[] Future = { "あした", "明日", "あす", "来週", "らいしゅう", "来年", "らいねん", "来月", "らいげつ", "あさって" };

    /// <summary>Исправленная фраза и пояснение по-русски — или null, если правила ошибок не нашли.</summary>
    public static (string fixedText, string why)? Check(string s)
    {
        var full = s.Trim();
        var t = full.TrimEnd('。', '.', '！', '!', '？', '?');
        string end = full.Length > t.Length ? full[t.Length..] : "。";
        if (t.EndsWith("ますでした")) return (t[..^5] + "ませんでした" + end, "«Не делал» — «…ませんでした». А «делал» — «…ました».");
        if (t.EndsWith("じゃありますか")) return (t[..^7] + "ですか" + end, "Вопрос «это…?» — просто «…ですか».");
        if (Past.Any(t.Contains))
        {
            if (t.EndsWith("ません")) return (t + "でした" + end, "Это уже было, поэтому «не делал» — «…ませんでした».");
            if (t.EndsWith("ます")) return (t[..^2] + "ました" + end, "Это уже было (вчера, на прошлой неделе), поэтому глагол кончается на «…ました».");
            if (t.EndsWith("です") && NaAdjI.Any(a => t.EndsWith(a + "です")))
                return (t[..^2] + "でした" + end, "Это слово с な, хоть и кончается на い. «Был таким» — просто «…でした».");
            if (t.EndsWith("いいです")) return (t[..^4] + "よかったです" + end, "いい — исключение. «Было хорошо» — «よかったです».");
            if (t.EndsWith("です") && Regex.IsMatch(t, "い(です)$")) return (t[..^3] + "かったです" + end, "«Был таким»: い меняй на かった — «…かったです».");
        }
        if (Future.Any(t.Contains))
        {
            if (t.EndsWith("ました")) return (t[..^3] + "ます" + end, "Этого ещё не было (завтра, на следующей неделе), поэтому «…ます».");
            if (t.EndsWith("ませんでした")) return (t[..^6] + "ません" + end, "Этого ещё не было, поэтому «не буду» — «…ません».");
        }
        return null;
    }
}
