using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using CheckBox = Matsubakira.Compat.CheckBox;
using Matsubakira.Controls;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>
/// «Свой текст → урок»: строчка из аниме, песня, пост или статья разбирается на слова (и в изменённых формах:
/// 食べました → 食べる). Видно, какие слова уже знакомы, какие новые; новые — в карточки одной кнопкой или выучить сразу.
/// </summary>
public sealed class OwnTextPage : UserControl, IPage
{
    public string Title => "Свой текст";

    sealed class Item
    {
        public required DictEntry E;
        public Word? W;                 // то же слово из курса — его перевод и карточка
        public int Count;
        public required string State;   // known · study · new
        public bool Pick;
    }

    readonly TextBox _box = new() { FontSize = 16, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, MinHeight = 110, MaxHeight = 260 };
    RText? _text;
    List<Item>? _items;
    bool _all, _busy;

    public OwnTextPage(string? text = null)
    {
        _box.FontFamily = U.R<FontFamily>("JpFont");
        _box.Watermark = "Вставь японский текст или ссылку на статью…";
        if (!string.IsNullOrWhiteSpace(text)) { _box.Text = text; _ = Parse(); }
    }

    public void OnShown() => Build();

    void Build()
    {
        var root = new StackPanel { MaxWidth = 960 };
        root.Children.Add(U.Header("文", "Свой текст", "Строчка из аниме, песня, пост или статья — разберу на слова: какие уже знаешь, какие новые. Новые — в карточки одной кнопкой."));

        var acts = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        acts.Children.Add(U.Btn(_busy ? "Разбираю…" : "Разобрать", () => _ = Parse(), "Primary", "").Also(b => b.IsEnabled = !_busy).M(0, 0, 8, 6));
        acts.Children.Add(U.Btn("Вставить из буфера", async () =>
        {
            if (TopLevel.GetTopLevel(this)?.Clipboard is not { } clip) return;
            var t = await clip.GetTextAsync();
            if (string.IsNullOrWhiteSpace(t)) { Shell.Toast("В буфере нет текста", "!"); return; }
            _box.Text = t;
            await Parse();
        }, "", "").M(0, 0, 8, 6));
        var input = U.Stack(_box.Detach(), acts); // поле живёт между перестройками страницы — сохраняет текст и курсор
        // недавние тексты — вернуться к разбору одним нажатием
        var recent = ProgressStore.P.OwnTexts.Where(t => t is { Length: >= 2 }).Take(6).ToList();
        if (recent.Count > 0)
        {
            var chips = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
            chips.Children.Add(U.T("Недавние", "Overline").CenterV().M(0, 0, 10, 6));
            foreach (var r in recent)
            {
                var body = r[1];
                chips.Children.Add(U.Btn(r[0], () => { _box.Text = body; _ = Parse(); }, "Outline").M(0, 0, 6, 6));
            }
            input.Children.Add(chips);
        }
        root.Children.Add(U.Card(input));

        if (_items != null && _text != null) root.Children.Add(Result(_text, _items).M(0, 18, 0, 0));
        Content = U.Page(root);
    }

    async Task Parse()
    {
        var raw = _box.Text?.Trim() ?? "";
        if (raw.Length == 0 || _busy) return;
        _busy = true; Build();
        try
        {
            if (Uri.TryCreate(raw, UriKind.Absolute, out var url) && url.Scheme is "http" or "https")
            {
                try { raw = await ReaderPage.FetchJapanese(url); }
                catch (Exception ex) { CrashReport.Warn("Загрузка статьи", ex); Shell.Toast("Не удалось открыть ссылку — проверь интернет или вставь текст", "!"); return; }
                if (raw.Length == 0) { Shell.Toast("На странице не нашлось японского текста", "!"); return; }
                _box.Text = raw;
            }
            if (raw.Length > 20_000) raw = raw[..20_000]; // разбор — по словарю, длинную книгу удобнее читать в «Книгах»
            if (!raw.Any(c => Reading.IsKanji(c) || c is >= 'ぁ' and <= 'ヿ')) { Shell.Toast("В тексте нет японских слов", "!"); return; }
            await JDict.LoadAsync();
            var first = raw.Split('\n', '。', '！', '？').Select(x => x.Trim()).FirstOrDefault(x => x.Length > 0) ?? raw;
            var title = first.Length > 18 ? first[..18] + "…" : first;
            _text = ReaderPage.ParseOwn(raw) with { Title = title };
            _items = Words(_text);
            _all = false;
            var saved = ProgressStore.P.OwnTexts;
            saved.RemoveAll(t => t is not { Length: >= 2 } || t[1] == raw);
            saved.Insert(0, new[] { title, raw });
            if (saved.Count > 12) saved.RemoveRange(12, saved.Count - 12);
            ProgressStore.Notify();
        }
        catch (Exception ex) { CrashReport.Warn("Свой текст: разбор", ex); Shell.Toast("Не получилось разобрать текст", "!"); }
        finally { _busy = false; Build(); }
    }

    /// <summary>Слова текста по порядку появления: с кандзи или катаканой (частицы и служебные слова не нужны в карточках).</summary>
    static List<Item> Words(RText t)
    {
        var byId = new Dictionary<string, Item>();
        var list = new List<Item>();
        foreach (var tok in t.Sentences.SelectMany(s => s.Tokens))
        {
            if (tok.Pos == "記号") continue;
            bool kanji = tok.Lemma.Any(Reading.IsKanji), kata = tok.Lemma.Length >= 2 && tok.Lemma.All(c => c is >= 'ァ' and <= 'ヺ' or 'ー');
            if (!kanji && !kata) continue;
            if (JDict.Lookup(tok.Lemma) is not { } e) continue;
            // слово написано каной (コーヒー) — и в карточке каной, а не редким написанием 珈琲
            if (!kanji && e.Kanji.Length > 0) e = e with { Kanji = "" };
            if (byId.TryGetValue(e.Id, out var it)) { it.Count++; continue; }
            var course = Db.Words.FirstOrDefault(w => w.Jp == e.Jp && Kana.ToHiragana(w.Kana) == Kana.ToHiragana(e.Kana));
            var card = ProgressStore.Card(e.Id) ?? (course != null ? ProgressStore.Card(course.Id) : null);
            string state = card is { Reps: > 0 } ? "known" : card != null || JDict.InStudy(e) ? "study" : "new";
            it = new Item { E = e, W = course, Count = 1, State = state, Pick = state == "new" && (e.Common || course != null) };
            byId[e.Id] = it;
            list.Add(it);
        }
        return list;
    }

    Control Result(RText t, List<Item> items)
    {
        var sp = new StackPanel();
        int known = items.Count(i => i.State == "known"), fresh = items.Count(i => i.State == "new");
        int pct = items.Count == 0 ? 100 : known * 100 / items.Count;

        var head = U.Cols("*", "auto");
        head.Children.Add(U.Stack(U.T("РАЗБОР", "Overline"),
            U.T(items.Count == 0 ? "Слов с кандзи и катаканой не нашлось" : $"{items.Count} {MainView.Plural(items.Count, "слово", "слова", "слов")} · знаешь {pct}% · новых {fresh}", "H2", 19).M(0, 4, 0, 0),
            U.T(pct >= 85 ? "Текст по силам — читай смело." : pct >= 50 ? "Выучи отмеченные слова — и читать станет намного легче." : "Много новых слов: начни с отмеченных, самых частых.", "Muted").M(0, 4, 0, 0)).CenterV());
        head.Children.Add(U.Btn("Читать текст", () => Shell.Open(new TextPage(t)), "Outline", "").CenterV().Col(1));
        sp.Children.Add(head);

        int picked = items.Count(i => i.Pick);
        var bar = new WrapPanel { Margin = new Thickness(0, 14, 0, 6) };
        bar.Children.Add(U.Btn($"Выучить сейчас ({picked})", () => Learn(items, now: true), "Primary", "").Also(b => b.IsEnabled = picked > 0).M(0, 0, 8, 6)
            .Tip("Знакомство со словами и проверка — они останутся в повторениях"));
        bar.Children.Add(U.Btn($"Только в карточки ({picked})", () => Learn(items, now: false), "", "").Also(b => b.IsEnabled = picked > 0).M(0, 0, 8, 6));
        bar.Children.Add(U.Btn("Отметить все новые", () => { foreach (var i in items) i.Pick = i.State == "new"; Build(); }, "Ghost").M(0, 0, 8, 6));
        bar.Children.Add(U.Btn("Снять отметки", () => { foreach (var i in items) i.Pick = false; Build(); }, "Ghost").M(0, 0, 8, 6));
        sp.Children.Add(bar);

        // сначала новые, потом в изучении и знакомые — порядок появления в тексте внутри групп
        var ordered = items.OrderBy(i => i.State switch { "new" => 0, "study" => 1, _ => 2 }).ToList();
        foreach (var it in _all ? ordered : ordered.Take(60)) sp.Children.Add(Row(it));
        if (!_all && ordered.Count > 60)
            sp.Children.Add(U.Btn($"Показать все ({ordered.Count})", () => { _all = true; Build(); }, "Ghost").Also(b => b.HorizontalAlignment = HorizontalAlignment.Left).M(0, 6, 0, 0));
        return U.Card(sp, new Thickness(22, 18, 22, 18));
    }

    Control Row(Item it)
    {
        var e = it.E;
        var g = U.Cols("auto", "190", "*", "auto");
        g.Margin = new Thickness(0, 6, 0, 0);
        if (it.State == "new")
        {
            var cb = new CheckBox { IsChecked = it.Pick, VerticalAlignment = VerticalAlignment.Center };
            cb.IsCheckedChanged += (_, _) => { it.Pick = cb.IsChecked == true; Build(); };
            g.Children.Add(cb);
        }
        else g.Children.Add(new Border { Width = 32 });
        bool hasKanji = e.Jp != e.Kana;
        g.Children.Add(U.Stack(U.Jp(e.Jp, 20), U.T(hasKanji ? $"{e.Kana} · {e.Romaji}" : e.Romaji, "Muted", 12.5)).CenterV().M(6, 0, 12, 0).Col(1));
        var ru = it.W?.Ru ?? Gloss(e.Pretty);
        g.Children.Add(U.T(ru, "Body", 13.5).Also(x => x.TextWrapping = TextWrapping.Wrap).CenterV().Col(2));
        var right = U.Row(8,
            it.Count > 1 ? U.T($"×{it.Count}", "Muted", 12).CenterV().Tip("Сколько раз встречается в тексте") : new Border(),
            it.State switch
            {
                "known" => U.Pill("знаешь", U.B("GoodSoft"), U.B("Good")),
                "study" => U.Pill("в карточках", U.B("Surface2"), U.B("Muted")),
                _ => U.Pill(e.Common ? "новое · частое" : "новое", U.B("AccentSoft"), U.B("Accent")),
            },
            U.SpeakBtnSmall(e.Kana)).CenterV().M(10, 0, 0, 0);
        g.Children.Add(right.Col(3));
        return new Border { BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 4, 0, 4), Child = g };
    }

    /// <summary>Коротко для списка: без ссылки «(см.) ゆく【行く】,», только первое из нумерованных значений.</summary>
    internal static string Gloss(string ru)
    {
        ru = System.Text.RegularExpressions.Regex.Replace(ru, @"^\(см\.\)[^,]*,\s*", "");
        int one = ru.IndexOf("1)", StringComparison.Ordinal);
        if (one >= 0)
        {
            int two = ru.IndexOf(" 2)", one, StringComparison.Ordinal);
            ru = (two > 0 ? ru[(one + 2)..two] : ru[(one + 2)..]).Trim(' ', ',', ';');
        }
        return ru.Length > 90 ? ru[..90].TrimEnd(' ', ',', ';') + "…" : ru;
    }

    void Learn(List<Item> items, bool now)
    {
        var picked = items.Where(i => i.Pick).ToList();
        if (picked.Count == 0) return;
        // слово из курса учим его карточкой, остальные — добавляем из словаря в «Мои слова»
        foreach (var i in picked) { if (i.W == null) JDict.AddToStudy(i.E); i.State = "study"; i.Pick = false; }
        var ids = picked.Select(i => i.W?.Id ?? i.E.Id).ToHashSet();
        // «только в карточки» — новая карточка сразу в повторении
        if (!now) { foreach (var id in ids) ProgressStore.P.Cards.TryAdd(id, new SrsCard()); ProgressStore.Notify(); }
        Build();
        if (now) Shell.Open(LearnSession.Words("Слова из текста", Db.Words.Where(w => ids.Contains(w.Id)).ToList()));
        else Shell.Toast($"{picked.Count} {MainView.Plural(picked.Count, "слово добавлено", "слова добавлены", "слов добавлено")} в карточки — придут на повторение", "語");
    }
}
