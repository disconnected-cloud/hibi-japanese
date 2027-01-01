using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Matsubakira.Controls;
using Matsubakira.Services;
using Matsubakira.Views;

namespace Matsubakira.Phone;

/// <summary>
/// Проверка телефонной раскладки: --page раздел, --open экран, --snap файл.png (снимок и выход),
/// --snapall папка (все экраны подряд — сверху и прокрученными). На Android флаги приходят из intent (отладочная сборка).
/// </summary>
public static class PhoneDebug
{
    public static string[]? Args;

    static string[] A => Args ?? Environment.GetCommandLineArgs();
    static string? Arg(string name) { var a = A; int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

    public static readonly (string name, Action open)[] Screens =
    {
        ("home", () => Shell.Go("home")),
        ("path", () => Shell.Go("path")),
        ("review", () => Shell.Go("review")),
        ("dict", () => Shell.Go("dict")),
        ("more", () => Shell.Go("more")),
        ("stats", () => Shell.Go("stats")),
        ("kana", () => Shell.Go("kana")),
        ("words", () => Shell.Go("words")),
        ("kanji", () => Shell.Go("kanji")),
        ("grammar", () => Shell.Go("grammar")),
        ("trainers", () => Shell.Go("trainers")),
        ("reader", () => Shell.Go("reader")),
        ("japan", () => Shell.Go("japan")),
        ("quests", () => Shell.Go("quests")),
        ("journal", () => Shell.Go("journal")),
        ("mytests", () => Shell.Go("mytests")),
        ("dialogs", () => Shell.Go("dialogs")),
        ("settings", () => Shell.Go("settings")),
        ("set-learn", () => { Shell.Go("settings"); Shell.Open(new SettingsPage("learn")); }),
        ("set-voice", () => { Shell.Go("settings"); Shell.Open(new SettingsPage("voice")); }),
        ("set-look", () => { Shell.Go("settings"); Shell.Open(new SettingsPage("look")); }),
        ("set-notify", () => { Shell.Go("settings"); Shell.Open(new SettingsPage("notify")); }),
        ("set-data", () => { Shell.Go("settings"); Shell.Open(new SettingsPage("data")); }),
        ("kanjisheet", () => { Shell.Go("kanji"); Dispatcher.UIThread.Post(() => { if (Shell.Main.GetVisualDescendants().OfType<Border>().FirstOrDefault(b => b.Width > 40 && b.Width == b.Height - 0 && b.Cursor != null) is { } t) t.RaiseEvent(new Avalonia.Input.TappedEventArgs(Avalonia.Input.Gestures.TappedEvent, null!)); }, DispatcherPriority.Loaded); }),
        ("search", () => { Shell.Go("more"); Shell.Main.OpenPalette(); }),
        ("unit", () => { Shell.Go("path"); Shell.Open(new UnitPage(Db.Course[0])); }),
        ("unit12", () => { Shell.Go("path"); Shell.Open(new UnitPage(Db.Course[12])); }),
        ("grammarlesson", () => { Shell.Go("grammar"); Shell.Open(new GrammarLessonPage(Db.Grammar[4])); }),
        ("flash", () => Shell.Open(new FlashSession("Демо", Db.Words.Take(5).Select(FlashSession.FromWord)))),
        ("kanjiflash", () => Shell.Open(new FlashSession("Демо", Db.Kanji.Take(5).Select(FlashSession.FromKanji)))),
        ("study", StudyPage.Start),
        ("dialog", () => { Shell.Go("dialogs"); Shell.Open(new DialogPage(Db.Dialogs[1])); }),
        ("text", () => { Shell.Go("reader"); Shell.Open(new TextPage(ReaderPage.Texts[0])); }),
        ("word", () => { Shell.Go("dict"); if (JDict.Lookup("猫") is { } e) Shell.Open(new WordPage(e)); }),
        ("writing", () => Shell.Open(new WritingPage())),
        ("writecheck", () => Shell.Open(WritingPage.For("語"))),
        ("tgpost", () => { Shell.Go("more"); Shell.Open(new TgPostPage(Db.Course[7])); }),
        ("tgrubrics", () => { Shell.Go("more"); Shell.Open(new TgRubricsPage()); }),
        ("player", () => Shell.Open(new PlayerPage())),
        ("owntext", () => Shell.Open(new OwnTextPage())),
        ("numbers", () => Shell.Open(new NumbersPage())),
        ("typing", () => Shell.Open(new TypingPage())),
        ("particles", () => Shell.Open(new ParticlesPage())),
        ("similar", () => Shell.Open(SimilarKanji.Quiz())),
        ("pairs", () => Shell.Open(new PairsPage())),
        ("radicals", () => Shell.Open(new RadicalsPage())),
        ("article", () => Shell.Open(new ArticlePage(JapanPage.All[0]))),
        ("quest", () => Shell.Open(new QuestRun(Db.Quests[0]))),
        ("memory", () => Shell.Open(new MemoryGame())),
        ("sprint", () => Shell.Open(new SprintGame())),
        ("conj", () => Shell.Open(Conj.Quiz())),
        ("onboard", () => Shell.Open(new OnboardingPage())),
        ("speech", () => Shell.Go("speech")),
        ("speechlesson", () => { Shell.Go("speech"); Shell.Open(new SpeechLessonPage(Db.SpeechLessons[1])); }),
        ("mic", () => Shell.Open(new MicCheckPage())),
        ("learn", () => Shell.Open(LearnSession.Words("Новые слова", Db.Words.Take(5).ToList(), () => { }))),
        ("weeksum", () => { Shell.Go("stats"); WeekSummary.ShowLatest(); }),
        ("search-q", () => { Shell.Go("more"); Shell.Main.OpenPalette(); Dispatcher.UIThread.Post(() => { if (Shell.Main.GetVisualDescendants().OfType<TextBox>().FirstOrDefault() is { } b) b.Text = "кошка"; }, DispatcherPriority.Loaded); }),
        ("wordofday", () => { Shell.Go("home"); WordOfDay.Show(force: true); }),
        ("confirm", () => { Shell.Go("home"); _ = Shell.Confirm("Сбросить весь прогресс? Это нельзя отменить.", "Сбросить", "Отмена"); }),
        // «Открыть с помощью → Hibi» для файла прогресса; HIBI_IMPORT — путь к своему файлу, иначе текущий прогресс
        ("importask", () => { Shell.Go("home"); _ = SettingsPage.ImportBytes(ImportSample(), "hibi-2026-12-13.json", ask: true); }),
        ("importdone", () => _ = SettingsPage.ImportBytes(ImportSample(), null, ask: false)),
    };

    static byte[] ImportSample() =>
        Environment.GetEnvironmentVariable("HIBI_IMPORT") is { Length: > 0 } f ? File.ReadAllBytes(f) : ProgressStore.Serialize();

    public static void Run(MainView v)
    {
        if (Arg("--page") is { } page) Shell.Go(page);
        if (Arg("--open") is { } open && Screens.FirstOrDefault(s => s.name == open).open is { } o) o();
        if (Arg("--snap") is { } snap) DispatcherTimer.RunOnce(() => { Snap(v, snap); Environment.Exit(0); }, TimeSpan.FromSeconds(2.5));
        if (Arg("--snapall") is { } dir) _ = SnapAll(v, dir, Arg("--only"));
        if (Arg("--taptest") is { } tap) _ = TapTest(v, tap);
    }

    /// <summary>
    /// --taptest файл: касания идут через входной канал окна (как от экрана), проверяется перевод слова — нажатием в уроке,
    /// долгим нажатием на карточках и кнопках — и что прокрутка, обычные нажатия и русский текст ничего не открывают.
    /// </summary>
    static async Task TapTest(MainView v, string outPath)
    {
        var log = new List<string>();
        string under = "";
        void Check(string what, bool ok, string got)
        {
            log.Add($"{(ok ? "ok  " : "FAIL")} {what}: {got}");
            if (!ok) { log.Add("     под пальцем: " + under); Snap(v, Path.ChangeExtension(outPath, ".fail.png")); }
        }
        try
        {
            await JDict.LoadAsync();
            await Task.Delay(1500);
            var top = TopLevel.GetTopLevel(v)!;
            var input = (Delegate)typeof(Avalonia.Platform.ITopLevelImpl).GetProperty("Input")!.GetValue(top.PlatformImpl)!;
            var all = typeof(TopLevel).Assembly.GetReferencedAssemblies().Select(System.Reflection.Assembly.Load).Append(typeof(TopLevel).Assembly).ToList();
            Type T(string n) => all.Select(a => a.GetType(n)).First(t => t != null)!;
            var device = Activator.CreateInstance(T("Avalonia.Input.TouchDevice"))!;
            long id = 0;
            ulong clock = 1000; // время касаний — своё, как его присылает экран: не зависит от того, занят ли компьютер
            void Touch(string type, Point p) => input.DynamicInvoke(Activator.CreateInstance(T("Avalonia.Input.Raw.RawTouchEventArgs"), device, clock, top,
                Enum.Parse(T("Avalonia.Input.Raw.RawPointerEventType"), type), p, Avalonia.Input.RawInputModifiers.None, id));
            async Task Press(Point p, int ms, double dy = 0)
            {
                id++;
                string Hit() => WordClick.Find(top.InputHitTest(p) as Visual, x => top.TranslatePoint(p, x) ?? default) is { } h ? $"«{h.text[h.index]}» в «{h.text}»" : "нет японского";
                under = $"{p.X:0},{p.Y:0} до касания {Hit()}";
                Touch("TouchBegin", p);
                under += $"; после {Hit()}";
                for (int i = 1; i <= 8 && dy != 0; i++) { await Task.Delay(16); clock += 16; Touch("TouchUpdate", p + new Point(0, dy * i / 8)); }
                if (ms > 100) await Task.Delay(ms);
                clock += (ulong)ms;
                Touch("TouchEnd", p + new Point(0, dy));
                clock += 5000;
                await Task.Delay(700);
                await Ready();
            }
            // видимая надпись с этим текстом и место знака в ней — в координатах окна
            Point At(string text, int skip = 0)
            {
                foreach (var tb in v.GetVisualDescendants().OfType<TextBlock>().Where(t => t.IsEffectivelyVisible && t.IsHitTestVisible))
                {
                    var s = tb.Inlines is { Count: > 0 } inl ? inl.Text ?? "" : tb.Text ?? "";
                    int i = s.IndexOf(text, StringComparison.Ordinal);
                    if (i < 0 || tb.TranslatePoint(tb.TextLayout.HitTestTextPosition(i).Center, top) is not { } p || !new Rect(top.Bounds.Size).Contains(p)) continue;
                    if (top.InputHitTest(p) is Visual hit && (hit == tb || hit.IsVisualAncestorOf(tb)) && skip-- == 0) return p;
                }
                throw new InvalidOperationException($"на экране нет «{text}»");
            }
            string Sheet() => v.GetVisualDescendants().OfType<TextBlock>().FirstOrDefault(t => t.Text == "СЛОВАРЬ") is { } head
                ? string.Join(" | ", head.FindAncestorOfType<ScrollViewer>()!.GetVisualDescendants().OfType<TextBlock>().Select(t => t.Text).Where(t => !string.IsNullOrWhiteSpace(t))) : "";
            // первый перевод ждёт распаковки словаря ударений: пока на листе «Разбираю…»
            async Task Ready()
            {
                var w = System.Diagnostics.Stopwatch.StartNew();
                bool busy = false;
                while (w.ElapsedMilliseconds < 5000 && v.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text is "Разбираю…" or "Открываю словарь…")) { busy = true; await Task.Delay(30); }
                if (busy) log.Add($"     …перевод появился ещё через {w.ElapsedMilliseconds} мс, до этого на листе «Разбираю…»");
            }
            string Page() => v.GetVisualDescendants().OfType<UserControl>().LastOrDefault(u => u is IPage && u.IsEffectivelyVisible)?.GetType().Name ?? "";

            Shell.Go("grammar"); await Task.Delay(900);
            await Press(At("です"), 700);
            Check("список грамматики, подержать слово на карточке", Sheet().Contains("です") && Page() == "GrammarPage", $"{Page()} · {Sheet()}");
            Shell.Main.CloseOverlay(); await Task.Delay(300);
            await Press(At("です"), 60);
            Check("список грамматики, обычное нажатие открывает урок", Sheet() == "" && Page() == "GrammarLessonPage", $"{Page()} · {Sheet()}");

            Shell.Go("grammar"); Shell.Open(new GrammarLessonPage(Db.Grammar[4])); await Task.Delay(900);
            await Press(At("飲"), 60);
            Check("урок, нажать на 飲みます", Sheet().Contains("飲む") && Sheet().Contains("пить"), Sheet());
            Snap(v, Path.ChangeExtension(outPath, ".word.png"));
            await Press(At("Вся фраза по словам"), 60);
            Check("«Вся фраза по словам»", Sheet().Contains("水") && Sheet().Contains("飲む"), Sheet());
            Snap(v, Path.ChangeExtension(outPath, ".phrase.png"));
            Shell.Main.CloseOverlay(); await Task.Delay(300);
            await Press(At("を"), 60);
            Check("урок, нажать на частицу を", Sheet().Contains("を"), Sheet());
            Shell.Main.CloseOverlay(); await Task.Delay(300);
            await Press(At("маленькое"), 60);
            Check("урок, нажать на русское слово", Sheet() == "", Sheet() == "" ? "ничего не открылось" : Sheet());
            var scroll = v.GetVisualDescendants().OfType<ScrollViewer>().First(s => s.IsEffectivelyVisible && s.Extent.Height > s.Viewport.Height + 300 && s.FindAncestorOfType<GrammarLessonPage>() != null);
            await Press(At("飲"), 60, -220);
            Check("урок, прокрутка пальцем по слову", Sheet() == "" && scroll.Offset.Y > 50, $"прокручено на {scroll.Offset.Y:0}, листа {(Sheet() == "" ? "нет" : "ОТКРЫЛСЯ")}");

            scroll.Offset = default; await Task.Delay(200);
            await Press(At("飲"), 700, -60);
            Check("урок, потянуть список и не отпускать палец", Sheet() == "", Sheet() == "" ? "листа нет" : Sheet());

            Shell.Go("path"); Shell.Open(new UnitPage(Db.Course[0])); await Task.Delay(900);
            await Press(At("コーヒー"), 60);
            Check("юнит, нажать на コーヒー в теории", Sheet().Contains("кофе"), Sheet());
            await Press(At("Подробнее о слове"), 60);
            Check("«Подробнее о слове»", Sheet() == "" && Page() == "WordPage", Page());

            bool? picked = null;
            Shell.Go("more"); Shell.Open(new QuizSession("Проверка", new List<QuizQ> { new() { Prompt = "студент", Answer = "学生", Options = new[] { "学生", "先生", "会社", "電車" }, OptionsJp = true, OnResult = r => picked = r } }, (_, _) => { }));
            await Task.Delay(900);
            await Press(At("先生"), 700);
            Check("квиз, подержать вариант ответа", Sheet().Contains("先生") && picked == null, $"ответ {(picked == null ? "не выбран" : "ВЫБРАН")} · {Sheet()}");
            Shell.Main.CloseOverlay(); await Task.Delay(300);
            await Press(At("学生"), 60);
            Check("квиз, обычное нажатие отвечает", Sheet() == "" && picked == true, $"ответ {picked}");
        }
        catch (Exception ex) { log.Add("FAIL " + (ex.InnerException ?? ex)); Snap(v, Path.ChangeExtension(outPath, ".fail.png")); }
        File.WriteAllLines(outPath, log);
        Environment.Exit(0);
    }

    static async Task SnapAll(MainView v, string dir, string? only)
    {
        Directory.CreateDirectory(dir);
        var log = new List<string>();
        await Task.Delay(1500);
        await JDict.LoadAsync();
        foreach (var (name, open) in Screens)
        {
            if (only != null && !only.Split(',').Contains(name)) continue;
            try
            {
                Shell.Main.CloseOverlay();
                Shell.Go("home");
                await Task.Delay(100);
                open();
                await Task.Delay(1100);
                Snap(v, Path.Combine(dir, name + ".png"));
                // ниже первого экрана — ещё два снимка прокрученной страницы
                var sv = v.GetVisualDescendants().OfType<ScrollViewer>().FirstOrDefault(s => s.Extent.Height > s.Viewport.Height + 40);
                for (int k = 1; k <= 2 && sv != null && sv.Extent.Height > sv.Viewport.Height * k * 0.85 + 40; k++)
                {
                    sv.Offset = new Vector(0, sv.Viewport.Height * k * 0.85);
                    await Task.Delay(400);
                    Snap(v, Path.Combine(dir, $"{name}-{k}.png"));
                }
                log.Add("ok   " + name + Overflow(v));
            }
            catch (Exception e) { log.Add($"FAIL {name}: {e.GetType().Name}: {e.Message}"); }
        }
        File.WriteAllLines(Path.Combine(dir, "log.txt"), log);
        Environment.Exit(0);
    }

    /// <summary>Что вылезает за правый край экрана — на телефоне это главная беда компьютерной раскладки.</summary>
    static string Overflow(MainView v)
    {
        var bad = new List<string>();
        double w = v.Bounds.Width;
        foreach (var c in v.GetVisualDescendants().OfType<Control>())
        {
            if (!c.IsEffectivelyVisible || c.Bounds.Width < 1) continue;
            if (c.FindAncestorOfType<ScrollViewer>() is { HorizontalScrollBarVisibility: not Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled }) continue;
            var p = c.TranslatePoint(new Point(c.Bounds.Width, 0), v);
            if (p is { } pt && pt.X > w + 1 && c is TextBlock or Button or Border { Classes.Count: > 0 })
                bad.Add($"{c.GetType().Name}{(c is TextBlock tb ? "«" + tb.Text?[..Math.Min(20, tb.Text.Length)] + "»" : "")}+{pt.X - w:0}");
            if (bad.Count > 6) break;
        }
        return bad.Count == 0 ? "" : "   за краем: " + string.Join(", ", bad);
    }

    public static void Snap(Control v, string path)
    {
        var top = TopLevel.GetTopLevel(v) ?? (Visual)v;
        double k = double.TryParse(Environment.GetEnvironmentVariable("HIBI_SNAP_SCALE"), System.Globalization.CultureInfo.InvariantCulture, out var kk) ? kk : 2;
        var size = new PixelSize((int)(top.Bounds.Width * k), (int)(top.Bounds.Height * k));
        using var rtb = new RenderTargetBitmap(size, new Vector(96 * k, 96 * k));
        rtb.Render(top);
        rtb.Save(path);
    }
}
