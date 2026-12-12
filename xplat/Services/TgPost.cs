using System.Text;
using Matsubakira.Views;

namespace Matsubakira.Services;

/// <summary>Настройки поста для Telegram: какие разделы включать и чем подписать. Хранятся в прогрессе.</summary>
public sealed class TgPostOptions
{
    public bool Theory { get; set; } = true;
    public bool Examples { get; set; } = true;
    public bool Kana { get; set; } = true;
    public bool Grammar { get; set; } = true;
    public bool Words { get; set; } = true;
    public bool Kanji { get; set; } = true;
    public bool Phrases { get; set; } = true;
    public bool Dialog { get; set; } = true;
    public bool Quiz { get; set; } = true;
    public bool Romaji { get; set; } = true;
    public bool Tags { get; set; } = true;
    public bool Cover { get; set; } = true;               // бот публикует обложку юнита перед текстом
    public bool WordsTable { get; set; } = true;          // и таблицу новых слов картинкой (кандзи · кана · латиница · перевод)
    public int MaxItems { get; set; } = 8;                 // слов, фраз, реплик, кандзи в разделе
    public string Format { get; set; } = "tg";             // tg — разметка Telegram, html — для ботов, text — без разметки
    public string Style { get; set; } = "short";           // short — коротко, подписью к альбому; full — все разделы, отдельным текстом
    public string ExtraTags { get; set; } = "#японский #kotodama";
    public string Signature { get; set; } = "";            // подпись канала: «@my_channel» или «Японский каждый день»
}

/// <summary>
/// Пост о юните для Telegram-канала: заголовок, разделы, проверка себя со спойлером, хэштеги.
/// Строится как модель (разделы → строки → куски с начертанием) и выводится в трёх форматах.
/// Длинный юнит делится на несколько сообщений по границам разделов — у Telegram предел 4096 знаков.
/// </summary>
public static class TgPost
{
    public const int Limit = 4096;
    const int Budget = 3900; // запас: Telegram считает длину после разбора разметки, эмодзи бывают из двух UTF-16

    public enum St { Plain, Bold, Italic, Spoiler, Code }
    public sealed record Span(string Text, St Style = St.Plain);
    public sealed record Line(Span[] Spans)
    {
        public static Line Of(params Span[] s) => new(s);
        public static readonly Line Empty = new(Array.Empty<Span>());
        public int Length => Spans.Sum(s => s.Text.Length);
    }
    public sealed record Section(string Emoji, string Title, List<Line> Lines);
    public sealed record Post(string Unit, List<Section> Sections, List<Line> Footer);

    static Span B(string t) => new(t, St.Bold);
    static Span I(string t) => new(t, St.Italic);
    static Span P(string t) => new(t);

    // ─────────── Сборка ───────────

    /// <summary>Подпись к фото у ботов Telegram — не длиннее 1024 знаков: короткий пост уходит подписью к альбому.</summary>
    public const int CaptionLimit = 1024;

    public static Post Build(CourseUnit u, TgPostOptions o) => o.Style == "full" ? BuildFull(u, o) : BuildShort(u, o);

    /// <summary>
    /// Короткий пост: суть одной фразой, два главных правила, несколько слов, пример и вопрос со спойлером.
    /// Не влезает в подпись к фото — убираем по шагу: слова, второе правило, пример, вопрос.
    /// </summary>
    public static Post BuildShort(CourseUnit u, TgPostOptions o)
    {
        Post p = null!;
        for (int cut = 0; cut <= 6; cut++)
        {
            p = Short(u, o, cut);
            if (VisibleLength(Split(p, u.Title)[0]) <= CaptionLimit - 16) break;
        }
        return p;
    }

    static string FirstSentence(string s, int max)
    {
        var m = System.Text.RegularExpressions.Regex.Match(s, @"^.+?[.!?](?=\s|$)");
        var t = m.Success ? m.Value : s;
        return t.Length <= max ? t : t[..max].TrimEnd(' ', ',', ';', '—') + "…";
    }

    static Post Short(CourseUnit u, TgPostOptions o, int cut)
    {
        var secs = new List<Section>();
        string R(string s) => o.Romaji ? Reading.WithRomaji(s) : s;

        // суть простыми словами (написана для каждого юнита), иначе — первая фраза теории
        if (u.Simple.Length > 0)
            secs.Add(new("💡", "Простыми словами", new() { Line.Of(P(R(cut >= 5 ? FirstSentence(u.Simple, 160) : u.Simple))) }));
        else if (u.Theory.Length > 0)
            secs.Add(new("💡", "Суть", new() { Line.Of(P(R(FirstSentence(u.Theory[0], cut >= 5 ? 110 : 200)))) }));

        // главное: правила грамматики юнита, иначе знаки каны или кандзи
        var main = new List<Line>();
        var lessons = u.Steps.Where(s => s.T == "grammar" && s.Id >= 1 && s.Id <= Db.Grammar.Length).Select(s => Db.Grammar[s.Id - 1]).ToList();
        // несколько уроков грамматики — по главному правилу из каждого (раньше второй урок юнита в пост не попадал)
        int points = lessons.Count >= 2 ? (cut >= 3 ? 2 : 3) : cut >= 3 ? 1 : 2;
        // по кругу: первое правило каждого урока, потом вторые (с «простыми словами» обычно совпадают первые правила)
        var order = Enumerable.Range(0, lessons.Count == 0 ? 0 : lessons.Max(g => g.Points.Length))
            .SelectMany(k => lessons.Where(g => k < g.Points.Length).Select(g => g.Points[k]));
        foreach (var pt in order)
            {
                if (main.Count >= points) break;
                // в образце уже есть перевод («〜させてください — «позвольте мне»») — пояснение не нужно; иначе одна короткая фраза
                var ex = pt.Pattern.Contains('—') || pt.Explain.Length == 0 ? "" : " — " + FirstSentence(pt.Explain, cut >= 4 || u.Simple.Length > 0 ? 70 : 110);
                main.Add(Line.Of(P("📌 "), B(pt.Pattern), P(ex)));
            }
        // знаки каны — все ряды урока (раньше два первых: в юните «ряды さ・た・な» не было な)
        if (main.Count == 0)
            main.AddRange(KanaRows(u.Steps.Where(s => s.T == "kana").ToList(), cut));
        if (main.Count > 0) secs.Add(new("📐", "Главное", main));

        // слова: новые слова юнита, иначе кандзи или фразы
        int nw = Math.Max(2, 5 - cut);
        var words = TgWords.Of(u).Take(nw).Select(w => Line.Of(new[] { P("▫️ "), B(w.Jp) }
            .Concat(o.Romaji ? new[] { P(" "), I(w.Romaji) } : Array.Empty<Span>())
            .Append(P(" — " + TgWords.Short(w.Ru))).ToArray())).ToList();
        if (words.Count == 0)
            words = u.Steps.Where(s => s.T == "kanji").SelectMany(s => KanjiOfStep(u, s).Take(Math.Min(nw, Math.Max(1, s.Count))))
                .Take(nw).Select(k => Line.Of(P("▫️ "), B(k.Char), P(" — " + TgWords.Short(k.Ru)))).ToList();
        if (words.Count == 0)
            words = u.Steps.Where(s => s.T == "speech" && s.Id >= 1 && s.Id <= Db.SpeechLessons.Length)
                .SelectMany(s => Db.SpeechLessons[s.Id - 1].Items).Take(Math.Min(nw, 3))
                .Select(i => Line.Of(P("▫️ "), B(i.Jp), P(" — " + i.Ru))).ToList();
        // пример не повторяет фразу из «Запомни»
        var shown = words.Select(w => string.Concat(w.Spans.Where(x => x.Style == St.Bold).Select(x => x.Text))).ToHashSet();
        var ex0 = u.Examples.FirstOrDefault(x => !shown.Contains(x.Jp.TrimEnd('。', '！', '？', '!', '?')) && !shown.Contains(x.Jp));
        if (ex0 == null && u.Examples.Length > 0 && words.Count > 1) { words.RemoveAll(w => w.Spans.Any(x => x.Style == St.Bold && u.Examples[0].Jp.StartsWith(x.Text))); ex0 = u.Examples[0]; }
        if (words.Count > 0) secs.Add(new("🗂", TgWords.Of(u).Count > 0 ? "Новые слова" : "Запомни", words));

        // кандзи юнита — одной строкой, если раздел слов занят словами
        var kanji = u.Steps.Where(s => s.T == "kanji").SelectMany(s => KanjiOfStep(u, s).Take(Math.Max(1, s.Count))).ToList();
        if (cut < 2 && kanji.Count > 0 && TgWords.Of(u).Count > 0)
            secs.Add(new("🈶", "Кандзи", new() { Line.Of(kanji.Take(6).SelectMany((k, i) => new[] { B(k.Char), P(" " + TgWords.Short(k.Ru) + (i < Math.Min(6, kanji.Count) - 1 ? " · " : kanji.Count > 6 ? $" · и ещё {kanji.Count - 6}" : "")) }).ToArray()) }));

        if (cut < 4 && ex0 is { } e)
        {
            var l = new List<Line> { Line.Of(B(e.Jp)) };
            if (o.Romaji) l.Add(Line.Of(I(e.Romaji)));
            l.Add(Line.Of(P("↳ " + e.Ru)));
            secs.Add(new("✍️", "Пример", l));
        }

        if (o.Quiz && cut < 6)
        {
            var q = u.Steps.Where(s => s.T == "grammar" && s.Id >= 1 && s.Id <= Db.Grammar.Length)
                .SelectMany(s => Db.Grammar[s.Id - 1].Quiz).FirstOrDefault();
            var l = new List<Line>();
            if (q != null)
            {
                l.Add(Line.Of(P("❓ "), B(q.Question), P(q.Ru.Length > 0 ? $" ({q.Ru})" : "")));
                l.Add(Line.Of(P(string.Join(" / ", q.Options) + " → "), new Span(q.Answer, St.Spoiler)));
            }
            else if ((TgWords.Of(u).Skip(nw).FirstOrDefault() ?? TgWords.Of(u).FirstOrDefault()) is { } w)
                l.Add(Line.Of(P("❓ Как перевести "), B(w.Jp), P("? → "), new Span(TgWords.Short(w.Ru), St.Spoiler)));
            // разговорные юниты — фраза, которой нет в посте; юниты каны — «хитрый» знак урока
            else if (u.Steps.Where(s => s.T == "speech" && s.Id >= 1 && s.Id <= Db.SpeechLessons.Length).SelectMany(s => Db.SpeechLessons[s.Id - 1].Items).Select(x => (x.Jp, x.Ru))
                         .Concat(u.Steps.Where(s => s.T == "dialog" && s.Id >= 1 && s.Id <= Db.Dialogs.Length).SelectMany(s => Db.Dialogs[s.Id - 1].Lines).Select(x => (x.Jp, x.Ru)))
                         .FirstOrDefault(x => !shown.Contains(x.Jp) && x.Jp != ex0?.Jp && x.Jp.Length <= 24) is { Jp: not null } ph)
                l.Add(Line.Of(P("❓ Как перевести "), B(ph.Jp), P("? → "), new Span(ph.Ru, St.Spoiler)));
            else if (u.Steps.Where(s => s.T == "kana").ToList() is { Count: > 0 } kss)
            {
                bool kata = kss[0].Script == "k";
                var cells = KanaCells(kss);
                // знак, чьё чтение не угадать по ряду (し, ち, つ, ふ…), иначе — последний в уроке
                var c = cells.FirstOrDefault(x => x.Romaji is "shi" or "chi" or "tsu" or "fu" or "n" or "ji" or "wo") ?? cells.LastOrDefault();
                if (c != null) l.Add(Line.Of(P("❓ Как читается "), B(c.Get(kata)), P("? → "), new Span(c.Romaji, St.Spoiler)));
            }
            if (l.Count > 0) secs.Add(new("🧠", "Проверь себя", l));
        }

        // что ещё внутри юнита — одной строкой: пост говорит обо всём уроке, а не только о части
        if (Inside(u, lessons.Count, kanji.Count) is { Length: > 0 } inside)
            secs.Add(new("📦", "В юните", new() { Line.Of(P(inside)) }));

        var footer = new List<Line>();
        if (o.Tags) footer.Add(Line.Of(P(($"#{u.Level} #юнит{u.Num} " + (o.ExtraTags ?? "").Trim()).Trim())));
        if (!string.IsNullOrWhiteSpace(o.Signature)) footer.Add(Line.Of(P(o.Signature.Trim())));
        return new Post($"Юнит {u.Num} · {u.Level}", secs, footer);
    }

    /// <summary>«теория · 2 урока грамматики · 26 слов · 5 кандзи · говорение · диалог «В кафе» · экзамен».</summary>
    static string Inside(CourseUnit u, int grammar, int kanji)
    {
        var parts = new List<string>();
        int kana = u.Steps.Count(s => s.T == "kana");
        if (kana > 0) parts.Add(kana == 1 ? "знакомство со знаками и квиз" : $"{kana} {Plural(kana, "урок", "урока", "уроков")} каны с квизом");
        if (grammar > 0) parts.Add($"{grammar} {Plural(grammar, "урок", "урока", "уроков")} грамматики с упражнениями");
        int words = TgWords.Of(u).Count;
        if (words > 0) parts.Add($"{words} {Plural(words, "слово", "слова", "слов")}");
        if (kanji > 0) parts.Add($"{kanji} кандзи с порядком черт");
        foreach (var st in u.Steps.Where(s => s.T == "speech" && s.Id >= 1 && s.Id <= Db.SpeechLessons.Length)) parts.Add($"говорение «{Db.SpeechLessons[st.Id - 1].Title}»");
        foreach (var st in u.Steps.Where(s => s.T == "dialog" && s.Id >= 1 && s.Id <= Db.Dialogs.Length)) parts.Add($"диалог «{Db.Dialogs[st.Id - 1].Title}»");
        if (parts.Count == 0) return "";
        parts.Add("итоговый тест");
        return string.Join(" · ", parts);
    }

    static string Plural(int n, string one, string few, string many) => MainView.Plural(n, one, few, many);

    /// <summary>Ряды каны компактно: «さ し す せ そ — sa shi su se so»; в тесной подписи — только знаки, по два ряда в строке.</summary>
    static List<KanaCell> KanaCells(List<CourseStep> steps) => steps.SelectMany(s => s.Rows != null
            ? s.Rows.Where(r => r >= 0 && r < Services.Kana.BasicGrid.Count).Select(r => Services.Kana.BasicGrid[r])
            : (s.Group ?? Services.Kana.Basic) switch
            {
                Services.Kana.Dakuten => Services.Kana.DakutenGrid,
                Services.Kana.Combo => Services.Kana.ComboGrid,
                _ => Services.Kana.BasicGrid,
            }).SelectMany(r => r.OfType<KanaCell>()).ToList();

    static IEnumerable<Line> KanaRows(List<CourseStep> steps, int cut)
    {
        if (steps.Count == 0) return Array.Empty<Line>();
        bool kata = steps[0].Script == "k";
        // шаги юнита (знакомство + повторение) часто берут те же ряды — каждый ряд один раз
        var seen = new HashSet<string>();
        var rows = steps.SelectMany(s => s.Rows != null
            ? s.Rows.Where(r => r >= 0 && r < Services.Kana.BasicGrid.Count).Select(r => Services.Kana.BasicGrid[r])
            : (s.Group ?? Services.Kana.Basic) switch
            {
                Services.Kana.Dakuten => Services.Kana.DakutenGrid,
                Services.Kana.Combo => Services.Kana.ComboGrid,
                _ => Services.Kana.BasicGrid,
            })
            .Select(r => r.OfType<KanaCell>().ToArray()).Where(r => r.Length > 0 && seen.Add(r[0].Hira)).ToList();
        if (cut < 3 && rows.Count <= 6)
            return rows.Select(r => Line.Of(B(string.Join(" ", r.Select(c => c.Get(kata)))), P(" — " + string.Join(" ", r.Select(c => c.Romaji)))));
        return rows.Chunk(rows.Count > 8 ? 3 : 2).Select(ch => Line.Of(B(string.Join("  ·  ", ch.Select(r => string.Join(" ", r.Select(c => c.Get(kata))))))));
    }

    public static Post BuildFull(CourseUnit u, TgPostOptions o)
    {
        var secs = new List<Section>();
        if (o.Theory && u.Theory.Length > 0)
        {
            var l = new List<Line>();
            foreach (var p in u.Theory) { if (l.Count > 0) l.Add(Line.Empty); l.Add(Line.Of(P(o.Romaji ? Reading.WithRomaji(p) : p))); }
            secs.Add(new("📖", "Теория", l));
        }
        if (o.Examples && u.Examples.Length > 0)
            secs.Add(new("✍️", "Примеры", Examples(u.Examples.Select(e => (e.Jp, e.Kana, e.Ru)), o)));

        foreach (var s in u.Steps)
        {
            switch (s.T)
            {
                case "kana" when o.Kana:
                    secs.Add(KanaSection(s)); break;
                case "grammar" when o.Grammar && s.Id >= 1 && s.Id <= Db.Grammar.Length:
                    secs.Add(GrammarSection(Db.Grammar[s.Id - 1], o)); break;
                case "words" when o.Words && s.Topic != null:
                {
                    var ws = Db.Words.Where(w => w.Topic == s.Topic).Take(o.MaxItems).ToList();
                    if (ws.Count == 0) break;
                    var l = ws.Select(w => Line.Of(new[] { P("▫️ "), B(w.Jp) }
                        .Concat(w.HasKanji ? new[] { P($"（{w.Kana}）") } : Array.Empty<Span>())
                        .Concat(o.Romaji ? new[] { P(" "), I(w.Romaji) } : Array.Empty<Span>())
                        .Append(P(" — " + w.Ru)).ToArray())).ToList();
                    var all = Db.Words.Count(w => w.Topic == s.Topic);
                    if (o.WordsTable && all > ws.Count) l.Add(Line.Of(I($"…и ещё {all - ws.Count} — все слова в таблице на картинке")));
                    secs.Add(new("🗂", "Слова: " + s.Topic, l));
                    break;
                }
                case "kanji" when o.Kanji:
                {
                    var ks = KanjiOfStep(u, s).Take(Math.Min(o.MaxItems, Math.Max(1, s.Count))).ToList();
                    if (ks.Count == 0) break;
                    var l = ks.Select(k => Line.Of(B(k.Char), P(" — " + k.Ru), P(Readings(k)))).ToList();
                    // у юнита бывает несколько шагов кандзи — заголовок с диапазоном знаков различает их
                    secs.Add(new("🈴", ks.Count > 1 ? $"Кандзи {s.Level ?? "N5"}: {ks[0].Char}…{ks[^1].Char}" : $"Кандзи {s.Level ?? "N5"}", l));
                    break;
                }
                case "speech" when o.Phrases && s.Id >= 1 && s.Id <= Db.SpeechLessons.Length:
                {
                    var sl = Db.SpeechLessons[s.Id - 1];
                    var l = Examples(sl.Items.Take(o.MaxItems).Select(i => (i.Jp, i.Kana, i.Ru)), o);
                    secs.Add(new("🗣", "Скажи вслух: " + sl.Title, l));
                    break;
                }
                case "dialog" when o.Dialog && s.Id >= 1 && s.Id <= Db.Dialogs.Length:
                {
                    var d = Db.Dialogs[s.Id - 1];
                    var l = new List<Line>();
                    foreach (var ln in d.Lines.Take(o.MaxItems))
                    {
                        var role = ln.Speaker >= 0 && ln.Speaker < d.Roles.Length ? d.Roles[ln.Speaker] : "";
                        if (l.Count > 0) l.Add(Line.Empty);
                        l.Add(Line.Of(B(role.Length > 0 ? role + ": " : "— "), P(ln.Jp)));
                        if (o.Romaji) l.Add(Line.Of(I(ln.Romaji)));
                        l.Add(Line.Of(P("↳ " + ln.Ru)));
                    }
                    secs.Add(new("💬", "Диалог: " + d.Title, l));
                    break;
                }
            }
        }
        if (o.Quiz && QuizSection(u) is { } q) secs.Add(q);

        var footer = new List<Line>();
        if (o.Tags)
        {
            var tags = $"#{u.Level} #юнит{u.Num} " + (o.ExtraTags ?? "").Trim();
            footer.Add(Line.Of(P(tags.Trim())));
        }
        if (!string.IsNullOrWhiteSpace(o.Signature)) footer.Add(Line.Of(P(o.Signature.Trim())));
        return new Post($"Юнит {u.Num} · {u.Level}", secs, footer);
    }

    static List<Line> Examples(IEnumerable<(string Jp, string Kana, string Ru)> items, TgPostOptions o)
    {
        var l = new List<Line>();
        foreach (var (jp, kana, ru) in items)
        {
            if (l.Count > 0) l.Add(Line.Empty);
            l.Add(Line.Of(P("▫️ "), B(jp)));
            if (o.Romaji) l.Add(Line.Of(I(Db.RomajiFor(jp, kana.Length > 0 ? kana : Db.KanaFor(jp) ?? jp))));
            l.Add(Line.Of(P("↳ " + ru)));
        }
        return l;
    }

    static Section KanaSection(CourseStep s)
    {
        bool kata = s.Script == "k";
        IEnumerable<KanaCell?[]> rows = s.Rows != null
            ? s.Rows.Where(r => r >= 0 && r < Services.Kana.BasicGrid.Count).Select(r => Services.Kana.BasicGrid[r])
            : (s.Group ?? Services.Kana.Basic) switch
            {
                Services.Kana.Dakuten => Services.Kana.DakutenGrid,
                Services.Kana.Combo => Services.Kana.ComboGrid,
                _ => Services.Kana.BasicGrid,
            };
        var l = rows.Select(r => r.OfType<KanaCell>().ToArray()).Where(r => r.Length > 0)
            .Select(r => Line.Of(r.SelectMany((c, i) => new[] { B(c.Get(kata)), P(" " + c.Romaji + (i < r.Length - 1 ? " · " : "")) }).ToArray()))
            .ToList();
        return new(kata ? "🔠" : "🔤", (kata ? "Катакана" : "Хирагана") + ": знаки урока", l);
    }

    static Section GrammarSection(GrammarLesson g, TgPostOptions o)
    {
        var l = new List<Line>();
        if (g.Intro.Length > 0) l.Add(Line.Of(P(g.Intro)));
        foreach (var pt in g.Points)
        {
            l.Add(Line.Empty);
            l.Add(Line.Of(P("📌 "), B(pt.Pattern)));
            if (pt.Explain.Length > 0) l.Add(Line.Of(P(pt.Explain)));
            foreach (var ex in pt.Examples.Take(1))
            {
                l.Add(Line.Of(P("▫️ "), B(ex.Jp)));
                if (o.Romaji) l.Add(Line.Of(I(ex.Romaji)));
                l.Add(Line.Of(P("↳ " + ex.Ru)));
            }
        }
        return new("📐", "Грамматика: " + g.Title, l);
    }

    /// <summary>Какие кандзи учит этот шаг: шаги одного уровня идут по порядку пути, каждый берёт следующие Count знаков.</summary>
    public static IEnumerable<KanjiInfo> KanjiOfStep(CourseUnit u, CourseStep step)
    {
        var level = step.Level ?? "N5";
        int skip = 0;
        foreach (var cu in Db.Course)
            foreach (var s in cu.Steps)
            {
                if (ReferenceEquals(s, step)) return Db.KanjiOf(level).Skip(skip);
                if (s.T == "kanji" && (s.Level ?? "N5") == level) skip += s.Count;
            }
        return Db.KanjiOf(level);
    }

    static string Readings(KanjiInfo k)
    {
        var parts = new[] { k.On, k.Kun }.Where(x => !string.IsNullOrWhiteSpace(x)).ToArray();
        return parts.Length == 0 ? "" : " (" + string.Join("; ", parts) + ")";
    }

    /// <summary>Проверь себя: два вопроса из грамматики юнита, иначе — перевод слов или фраз. Ответ — под спойлером.</summary>
    static Section? QuizSection(CourseUnit u)
    {
        var l = new List<Line>();
        var rnd = new Random(u.Id * 31);
        var gq = u.Steps.Where(s => s.T == "grammar" && s.Id >= 1 && s.Id <= Db.Grammar.Length)
            .SelectMany(s => Db.Grammar[s.Id - 1].Quiz.Take(1)).Take(2);
        foreach (var q in gq)
            {
                if (l.Count > 0) l.Add(Line.Empty);
                l.Add(Line.Of(P("❓ "), B(q.Question), P(q.Ru.Length > 0 ? $" ({q.Ru})" : "")));
                l.Add(Line.Of(P("Варианты: " + string.Join(" / ", q.Options))));
                l.Add(Line.Of(P("Ответ: "), new Span(q.Answer, St.Spoiler)));
            }
        if (l.Count == 0)
        {
            var pairs = u.Steps.SelectMany(s => s.T switch
            {
                "words" when s.Topic != null => Db.Words.Where(w => w.Topic == s.Topic).Take(8).Select(w => (w.Jp, w.Ru)),
                "speech" when s.Id >= 1 && s.Id <= Db.SpeechLessons.Length => Db.SpeechLessons[s.Id - 1].Items.Select(i => (i.Jp, i.Ru)),
                "dialog" when s.Id >= 1 && s.Id <= Db.Dialogs.Length => Db.Dialogs[s.Id - 1].Lines.Select(x => (x.Jp, x.Ru)),
                _ => Enumerable.Empty<(string, string)>(),
            }).Concat(u.Examples.Select(e => (e.Jp, e.Ru))).Distinct().OrderBy(_ => rnd.Next()).Take(3).ToList();
            foreach (var (jp, ru) in pairs)
                l.Add(Line.Of(P("❓ Как перевести "), B(jp), P("? → "), new Span(Answer(ru), St.Spoiler)));
        }
        if (l.Count == 0) return null;
        l.Add(Line.Empty);
        l.Add(Line.Of(I("Нажми на скрытый текст, чтобы увидеть ответ 👆")));
        return new("🧠", "Проверь себя", l);
    }

    /// <summary>Ответ без учебной пометки в скобках и точки: «Синий (только хирагана).» → «Синий».</summary>
    public static string Answer(string ru)
    {
        var t = System.Text.RegularExpressions.Regex.Replace(ru.Trim(), @"\s*\([^()]*\)\s*\.?$", "").TrimEnd('.', ' ');
        return t.Length > 0 ? t : ru.Trim();
    }

    // ─────────── Деление на сообщения ───────────

    /// <summary>Сообщения поста: каждое — заголовок, разделы и (в последнем) подвал; каждое не длиннее предела Telegram.</summary>
    public static List<List<Line>> Split(Post p, string title)
    {
        var head = new List<Line> { Line.Of(P("⛩ " + p.Unit)), Line.Of(B(title)) };
        var chunks = new List<List<Line>>();
        foreach (var s in p.Sections)
        {
            var lines = new List<Line> { Line.Of(P(s.Emoji + " "), B(s.Title)) };
            lines.AddRange(s.Lines);
            // раздел длиннее одного сообщения режем по пустым строкам (абзацам)
            var cur = new List<Line>();
            foreach (var ln in lines)
            {
                if (Len(cur) + ln.Length + 1 > Budget - 200 && cur.Count > 1) { chunks.Add(cur); cur = new List<Line> { Line.Of(P(s.Emoji + " "), B(s.Title + " (продолжение)")) }; }
                cur.Add(ln);
            }
            chunks.Add(cur);
        }

        var posts = new List<List<Line>>();
        var post = new List<Line>(head);
        foreach (var c in chunks)
        {
            if (post.Count > 0 && Len(post) + 2 + Len(c) > Budget && post.Count > head.Count)
            {
                posts.Add(post);
                post = new List<Line> { Line.Of(P("⛩ " + p.Unit + " · продолжение")), Line.Of(B(title)) };
            }
            post.Add(Line.Empty);
            post.AddRange(c);
        }
        if (p.Footer.Count > 0)
        {
            if (Len(post) + 2 + Len(p.Footer) > Budget) { posts.Add(post); post = new List<Line> { Line.Of(P("⛩ " + p.Unit)), Line.Of(B(title)) }; }
            post.Add(Line.Empty);
            post.AddRange(p.Footer);
        }
        posts.Add(post);
        if (posts.Count > 1)
            for (int i = 0; i < posts.Count; i++)
                posts[i][0] = Line.Of(P($"⛩ {p.Unit} · часть {i + 1} из {posts.Count}"));
        return posts;
    }

    static int Len(List<Line> ls) => ls.Sum(l => l.Length + 1);

    /// <summary>Готовые тексты сообщений юнита в выбранном формате.</summary>
    public static List<string> Render(CourseUnit u, TgPostOptions o) =>
        Split(Build(u, o), u.Title).Select(m => Render(m, o.Format)).ToList();

    // ─────────── Форматы ───────────

    public static string Render(List<Line> lines, string format)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < lines.Count; i++)
        {
            if (i > 0) sb.Append('\n');
            foreach (var s in lines[i].Spans) sb.Append(format switch { "html" => Html(s), "text" => Text(s), _ => Markdown(s) });
        }
        // пустых строк подряд не бывает больше одной
        var t = sb.ToString();
        while (t.Contains("\n\n\n")) t = t.Replace("\n\n\n", "\n\n");
        return t.Trim('\n');
    }

    /// <summary>Разметка, которую Telegram (компьютер и телефон) сам превращает в оформление при отправке.</summary>
    static string Markdown(Span s) => s.Style switch
    {
        St.Bold => $"**{s.Text}**",
        St.Italic => $"__{s.Text}__",
        St.Spoiler => $"||{s.Text}||",
        St.Code => $"`{s.Text}`",
        _ => s.Text,
    };

    /// <summary>HTML для Bot API (parse_mode=HTML) и сервисов отложенного постинга.</summary>
    static string Html(Span s)
    {
        var t = s.Text.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
        return s.Style switch
        {
            St.Bold => $"<b>{t}</b>",
            St.Italic => $"<i>{t}</i>",
            St.Spoiler => $"<tg-spoiler>{t}</tg-spoiler>",
            St.Code => $"<code>{t}</code>",
            _ => t,
        };
    }

    static string Text(Span s) => s.Style == St.Spoiler ? $"[{s.Text}]" : s.Text;

    /// <summary>Длина сообщения так, как её считает Telegram: текст без разметки, в символах UTF-16.</summary>
    public static int VisibleLength(List<Line> lines) => Render(lines, "text").Length;
}
