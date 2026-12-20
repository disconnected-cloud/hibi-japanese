using System.Text;
using System.Text.Json.Serialization;

namespace Matsubakira.Services;

/// <summary>Слово своего теста: написание, чтение и перевод (перевод ученик может поправить).</summary>
public sealed class TestWord
{
    public string Jp { get; set; } = "";
    public string Kana { get; set; } = "";
    public string Ru { get; set; } = "";

    [JsonIgnore] public bool HasKanji => Jp.Any(Reading.IsKanji);
    [JsonIgnore] public string Romaji => Services.Kana.ToRomaji(Kana.Length > 0 ? Kana : Jp);
    /// <summary>Ключ для сравнения: одно и то же слово, даже если чтение записано катаканой.</summary>
    [JsonIgnore] public string Key => Jp + "|" + Services.Kana.ToHiragana(Kana);
}

/// <summary>«Мой тест»: набор слов, который ученик собрал сам, и как его показывать.</summary>
public sealed class UserTest
{
    public string Id { get; set; } = "";
    public string Name { get; set; } = "";
    public string Show { get; set; } = "kanji";      // kanji — кандзи, kana — только кана, ruby — кандзи с фуриганой
    public string Mode { get; set; } = "cards";      // последний режим: cards — карточки, choice — выбор, type — ввод
    public bool Reverse { get; set; }                // последнее направление: false — японский → русский
    public List<TestWord> Words { get; set; } = new();
    public DateTime Updated { get; set; }            // для синхронизации: побеждает более позднее изменение
}

/// <summary>Вариант из словаря для поля ввода: Eng — перевода на русский нет, взят английский.</summary>
public sealed record TestCandidate(string Jp, string Kana, string Ru, bool Eng, bool Common, bool Course)
{
    public TestWord ToWord() => new() { Jp = Jp, Kana = Kana, Ru = Ru };
}

/// <summary>
/// «Мои тесты»: свои наборы слов. Хранятся в прогрессе (progress.json) — попадают в автокопии, экспорт и синхронизацию.
/// Здесь же — поиск слова для поля ввода (кандзи, кана, ромадзи или по-русски) и проверка ответов.
/// </summary>
public static class MyTests
{
    public static List<UserTest> All => ProgressStore.P.MyTests;

    /// <summary>Флаг удалённого теста: флаги при синхронизации объединяются, так удаление доходит и до другого компьютера.</summary>
    public const string DeletedFlag = "mytest-del:";

    public static UserTest Create(string? name = null)
    {
        var t = new UserTest { Id = NewId(), Name = name ?? FreeName("Мой тест"), Updated = DateTime.Now };
        All.Insert(0, t);
        ProgressStore.Notify();
        return t;
    }

    public static UserTest Duplicate(UserTest src)
    {
        var t = new UserTest
        {
            Id = NewId(), Name = FreeName(src.Name + " (копия)"), Show = src.Show, Mode = src.Mode, Reverse = src.Reverse, Updated = DateTime.Now,
            Words = src.Words.Select(w => new TestWord { Jp = w.Jp, Kana = w.Kana, Ru = w.Ru }).ToList(),
        };
        All.Insert(Math.Max(0, All.IndexOf(src)) + 1, t);
        ProgressStore.Notify();
        return t;
    }

    public static void Delete(UserTest t)
    {
        All.Remove(t);
        ProgressStore.P.Flags.Add(DeletedFlag + t.Id);
        ProgressStore.Notify();
    }

    /// <summary>Тест изменён: время правки (для синхронизации) и отложенное сохранение.</summary>
    public static void Touch(UserTest t)
    {
        t.Updated = DateTime.Now;
        ProgressStore.Notify();
    }

    static string NewId() => Guid.NewGuid().ToString("N")[..12];

    /// <summary>«Мой тест», «Мой тест 2»… — без повторов в списке.</summary>
    static string FreeName(string baseName)
    {
        if (!All.Any(t => t.Name == baseName)) return baseName;
        for (int i = 2; ; i++) if (!All.Any(t => t.Name == $"{baseName} {i}")) return $"{baseName} {i}";
    }

    /// <summary>Добавить слово, если такого в тесте ещё нет. false — уже есть.</summary>
    public static bool Add(UserTest t, TestWord w)
    {
        if (w.Jp.Length == 0 || t.Words.Any(x => x.Key == w.Key)) return false;
        t.Words.Add(w);
        Touch(t);
        return true;
    }

    // ─────────── Поиск слова для поля ввода ───────────

    static bool IsCyr(char c) => c is >= 'а' and <= 'я' or >= 'А' and <= 'Я' or 'ё' or 'Ё';

    /// <summary>Что ученик ввёл, в виде для поиска: ромадзи → хирагана, катакана остаётся (コーヒー ищется как есть).</summary>
    public static string ToJapanese(string input)
    {
        var q = input.Trim();
        return q.Length > 0 && q.All(c => c < 128) ? Kana.FromRomaji(q.ToLowerInvariant().Replace(" ", "")) : q;
    }

    /// <summary>
    /// Слова из словаря для введённого текста: сначала слова курса (у них короткие выверенные переводы), потом JMdict.
    /// Перевод — первое значение; у статей без русского — английский (Eng). Пусто — словарь ещё не загружен или ничего нет.
    /// </summary>
    public static List<TestCandidate> Candidates(string input, int limit = 6)
    {
        var res = new List<TestCandidate>();
        var q = input.Trim();
        if (q.Length == 0) return res;
        bool cyr = q.Any(IsCyr);
        var jq = cyr ? q : ToJapanese(q);
        var hq = Kana.ToHiragana(jq);
        var keys = new HashSet<string>();
        void Add(string jp, string kana, string ru, bool common, bool course)
        {
            if (!keys.Add(jp + "|" + Kana.ToHiragana(kana))) return;
            // то же слово есть в курсе — берём его перевод: он короче и понятнее словарного
            var cw = course ? null : CourseWord(jp, kana);
            bool eng = cw == null && ru.StartsWith("англ.: ", StringComparison.Ordinal);
            res.Add(new TestCandidate(jp, kana, cw?.Ru ?? (eng ? ru["англ.: ".Length..] : ru), eng, common || cw != null, course || cw != null));
        }
        if (!cyr)
            foreach (var w in Db.Words.Where(w => w.Jp == jq || Kana.ToHiragana(w.Kana) == hq).Take(limit))
                Add(w.Jp, w.Kana, w.Ru, true, true);
        foreach (var e in JDict.Search(cyr ? q : jq, limit * 2))
        {
            if (res.Count >= limit) break;
            Add(e.Jp, e.Kana, e.Short, e.Common, false);
        }
        return res.Take(limit).ToList();
    }

    static Word? CourseWord(string jp, string kana)
    {
        var h = Kana.ToHiragana(kana);
        return Db.Words.FirstOrDefault(w => w.Jp == jp && Kana.ToHiragana(w.Kana) == h);
    }

    /// <summary>
    /// Строка списка → слово теста. Перевод можно дать в той же строке: «猫 — кошка», «neko; кот», «ねこ<Tab>кошка».
    /// Нет в словаре — слово всё равно добавляется (чтение кандзи — по разбору, перевод — пустой, его допишут).
    /// </summary>
    public static TestWord? FromLine(string line)
    {
        line = line.Trim().TrimStart('-', '•', '*', '·').Trim();
        // нумерация списка: «1. 猫», «2) 犬»
        int dot = 0;
        while (dot < line.Length && char.IsDigit(line[dot])) dot++;
        if (dot > 0 && dot < line.Length && line[dot] is '.' or ')') line = line[(dot + 1)..].Trim();
        if (line.Length == 0) return null;
        string word = line, ru = "";
        foreach (var sep in new[] { "\t", " — ", " – ", " - ", " = ", ";", ":", "=" })
        {
            int at = line.IndexOf(sep, StringComparison.Ordinal);
            if (at <= 0) continue;
            word = line[..at].Trim(); ru = line[(at + sep.Length)..].Trim();
            break;
        }
        if (word.Length == 0) return null;
        var c = Candidates(word, 1).FirstOrDefault();
        // по-русски слово ищется только в словаре: без находки добавлять нечего
        if (c == null && word.Any(IsCyr)) return null;
        var w = c?.ToWord() ?? Raw(word);
        if (ru.Length > 0) w.Ru = ru;
        return w;
    }

    /// <summary>Слово, которого нет в словаре: как ввели (ромадзи — каной), чтение кандзи — по разбору.</summary>
    public static TestWord Raw(string input)
    {
        var jp = ToJapanese(input);
        var kana = jp.Any(Reading.IsKanji) ? (JDict.Loaded ? Reading.Of(jp) : "") : jp;
        return new TestWord { Jp = jp, Kana = kana, Ru = "" };
    }

    /// <summary>Много строк сразу (вставка списка). Повторы и пустые строки пропускаются. Возвращает число добавленных.</summary>
    public static int AddLines(UserTest t, string text)
    {
        int n = 0;
        foreach (var line in text.Split('\n', '\r'))
            if (FromLine(line) is { } w && Add(t, w)) n++;
        return n;
    }

    // ─────────── Показ и проверка ───────────

    /// <summary>Как показать слово: кандзи или кана (у слов без кандзи — всегда кана). Фуригану рисует U.Ruby.</summary>
    public static string Front(TestWord w, string show) => show == "kana" && w.Kana.Length > 0 ? w.Kana : w.Jp;

    /// <summary>Значения перевода: «кошка, кот (животное); киска» → {кошка, кот, киска}.</summary>
    public static List<string> Senses(string ru)
    {
        var clean = System.Text.RegularExpressions.Regex.Replace(ru, @"\([^)]*\)|\d+\)", " ");
        var list = clean.Split(new[] { ',', ';', '/', '、' }, StringSplitOptions.RemoveEmptyEntries).Select(NormRu).Where(s => s.Length > 0).ToList();
        var whole = NormRu(ru);
        if (whole.Length > 0 && !list.Contains(whole)) list.Add(whole);
        return list;
    }

    static string NormRu(string s)
    {
        var sb = new StringBuilder();
        foreach (var c in s.Normalize(NormalizationForm.FormKC).ToLowerInvariant().Replace('ё', 'е'))
            if (char.IsLetterOrDigit(c) || c == ' ' || c == '-') sb.Append(c);
        return string.Join(' ', sb.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>Кана и ромадзи — одно чтение: «toukyou», «tōkyō», «tokyo» и «とうきょう» равны (долгие гласные не важны).</summary>
    static string Loose(string s)
    {
        s = s.Normalize(NormalizationForm.FormKC).ToLowerInvariant().Replace(" ", "").Replace("'", "").Replace("-", "").Replace("ー", "");
        s = s.Replace("ā", "a").Replace("ī", "i").Replace("ū", "u").Replace("ē", "e").Replace("ō", "o").Replace("â", "a").Replace("ô", "o").Replace("û", "u");
        if (s.Any(c => c >= 128)) s = Kana.ToRomaji(Kana.ToHiragana(s)).Replace(" ", "").Replace("'", "").Replace("-", "");
        return s.Replace("ou", "o").Replace("oo", "o").Replace("uu", "u").Replace("aa", "a").Replace("ii", "i").Replace("ee", "e");
    }

    /// <summary>
    /// Проверка ввода. toJapanese — ответ по-японски: кана, ромадзи или само написание с кандзи.
    /// Иначе — перевод: любое из значений, без учёта регистра, «ё» и одной опечатки в словах от пяти букв.
    /// </summary>
    public static bool Check(TestWord w, string typed, bool toJapanese)
    {
        if (typed.Trim().Length == 0) return false;
        if (toJapanese)
        {
            var t = typed.Trim().Normalize(NormalizationForm.FormKC);
            if (t == w.Jp) return true;
            var reading = w.Kana.Length > 0 ? w.Kana : w.Jp;
            return !reading.Any(Reading.IsKanji) && Loose(t) == Loose(reading);
        }
        var n = NormRu(typed);
        if (n.Length == 0) return false;
        return Senses(w.Ru).Any(s => s == n || s.Length >= 5 && Distance(s, n) <= 1);
    }

    /// <summary>Расстояние Левенштейна (опечатка в одну букву).</summary>
    static int Distance(string a, string b)
    {
        if (Math.Abs(a.Length - b.Length) > 1) return 2;
        var prev = new int[b.Length + 1]; var cur = new int[b.Length + 1];
        for (int j = 0; j <= b.Length; j++) prev[j] = j;
        for (int i = 1; i <= a.Length; i++)
        {
            cur[0] = i;
            for (int j = 1; j <= b.Length; j++)
                cur[j] = Math.Min(Math.Min(cur[j - 1] + 1, prev[j] + 1), prev[j - 1] + (a[i - 1] == b[j - 1] ? 0 : 1));
            (prev, cur) = (cur, prev);
        }
        return prev[b.Length];
    }

    /// <summary>
    /// Четыре варианта ответа (правильный среди них): другие слова теста, а если их меньше трёх — похожие слова курса
    /// (та же тема, затем слова той же длины). Варианты с тем же смыслом или написанием отбрасываются.
    /// </summary>
    public static List<TestWord> Options(UserTest t, TestWord answer, bool reverse, int count = 4)
    {
        string KeyOf(TestWord w) => reverse ? Front(w, t.Show) : w.Ru;
        var pool = new Dictionary<string, TestWord>();
        void Put(TestWord w) { var k = KeyOf(w); if (k.Length > 0 && !pool.ContainsKey(k) && w.Key != answer.Key) pool[k] = w; }
        foreach (var w in t.Words.Where(w => w.Ru.Length > 0)) Put(w);
        if (pool.Count < count - 1)
        {
            var cw = CourseWord(answer.Jp, answer.Kana);
            var similar = Db.Words.Where(w => cw != null ? w.Topic == cw.Topic : Math.Abs(w.Jp.Length - answer.Jp.Length) <= 1 && w.Level is "N5" or "N4").Shuffled();
            foreach (var w in similar.Concat(Db.Words.Where(w => w.Level == "N5").Shuffled()))
            {
                if (pool.Count >= 24) break;
                Put(new TestWord { Jp = w.Jp, Kana = w.Kana, Ru = w.Ru });
            }
        }
        var keys = Controls.QuizSession.MakeOptions(KeyOf(answer), pool.Keys, count);
        return keys.Select(k => k == KeyOf(answer) ? answer : pool[k]).ToList();
    }

    /// <summary>
    /// «Добавить все в мои карточки»: слова курса — своей карточкой, остальные — в «Мои слова» (как из словаря).
    /// Новая карточка сразу придёт на повторение. Возвращает, сколько слов добавлено впервые.
    /// </summary>
    public static int AddToCards(UserTest t)
    {
        int n = 0;
        foreach (var w in t.Words.Where(w => w.Jp.Length > 0 && w.Ru.Length > 0))
        {
            var kana = w.Kana.Length > 0 ? w.Kana : w.Jp;
            var id = CourseWord(w.Jp, kana)?.Id;
            if (id == null)
            {
                id = "w:" + w.Jp + "|" + kana;
                if (!ProgressStore.P.CustomWords.Any(c => c[0] == w.Jp && c[1] == kana)) ProgressStore.P.CustomWords.Add(new[] { w.Jp, kana, w.Ru });
            }
            if (ProgressStore.P.Cards.TryAdd(id, new SrsCard())) n++;
        }
        ProgressStore.Notify();
        return n;
    }

    /// <summary>Чужой или старый файл: null вместо списков, тест без Id, неизвестный вид показа.</summary>
    public static void Normalize(Progress p)
    {
        p.MyTests ??= new();
        p.MyTests.RemoveAll(t => t == null);
        foreach (var t in p.MyTests)
        {
            if (string.IsNullOrEmpty(t.Id)) t.Id = NewId();
            t.Name ??= ""; t.Words ??= new();
            if (t.Show is not ("kanji" or "kana" or "ruby")) t.Show = "kanji";
            if (t.Mode is not ("cards" or "choice" or "type")) t.Mode = "cards";
            t.Words.RemoveAll(w => w == null || string.IsNullOrEmpty(w.Jp));
            foreach (var w in t.Words) { w.Kana ??= ""; w.Ru ??= ""; }
        }
    }

    /// <summary>Синхронизация: тест с более поздней правкой побеждает, удалённые на любом компьютере — удаляются.</summary>
    public static void Merge(Progress mine, Progress other)
    {
        foreach (var t in other.MyTests)
        {
            int i = mine.MyTests.FindIndex(x => x.Id == t.Id);
            if (i < 0) mine.MyTests.Add(t);
            else if (t.Updated > mine.MyTests[i].Updated) mine.MyTests[i] = t;
        }
        mine.MyTests.RemoveAll(t => mine.Flags.Contains(DeletedFlag + t.Id) || other.Flags.Contains(DeletedFlag + t.Id));
    }
}
