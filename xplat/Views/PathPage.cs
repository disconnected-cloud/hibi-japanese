using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using RadioButton = Matsubakira.Compat.RadioButton;
using CheckBox = Matsubakira.Compat.CheckBox;
using ToggleButton = Matsubakira.Compat.ToggleButton;
using Matsubakira.Controls;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>Логика пути обучения: состояние шагов, блокировки юнитов, запуск активностей.</summary>
public static class Course
{
    static HashSet<string> F => ProgressStore.P.Flags;
    public static string TheoryKey(CourseUnit u) => "theory:" + u.Id;
    static string KanaKey(CourseUnit u, int i) => $"kana:{u.Id}:{i}";

    public static bool StepDone(CourseUnit u, int i)
    {
        var s = u.Steps[i];
        return s.T switch
        {
            "kana" => F.Contains(KanaKey(u, i)),
            "speech" => F.Contains("speech:" + s.Id),
            "dialog" => F.Contains("dialog:" + s.Id),
            "grammar" => ProgressStore.P.GrammarDone.Contains(s.Id),
            "words" => WordsStarted(s.Topic!) >= Math.Min(10, Db.Words.Count(w => w.Topic == s.Topic)),
            "kanji" => Db.KanjiOf(s.Level ?? "N5").Count(k => ProgressStore.Card(k.Id) != null) >= s.Count,
            _ => false,
        };
    }

    static int WordsStarted(string topic) => Db.Words.Count(w => w.Topic == topic && ProgressStore.Card(w.Id) != null);

    public static int DoneCount(CourseUnit u) => (F.Contains(TheoryKey(u)) ? 1 : 0) + Enumerable.Range(0, u.Steps.Length).Count(i => StepDone(u, i));
    public static int Total(CourseUnit u) => u.Steps.Length + 1;
    public static bool Complete(CourseUnit u) => F.Contains("skip:" + u.Id) || DoneCount(u) == Total(u);
    /// <summary>Открыт, если пройден предыдущий — или если ученик уже начинал этот юнит
    /// (в 2.0 в старые юниты добавились уроки: пройденное дальше не должно закрыться).</summary>
    public static bool Unlocked(CourseUnit u) => Prev(u) is not { } p || Complete(p) || F.Contains(TheoryKey(u)) || (Next(u) is { } n && F.Contains(TheoryKey(n)));
    /// <summary>Соседи по порядку «Пути» (Num), а не по Id: новые юниты вставлены внутрь уровней.</summary>
    public static CourseUnit? Prev(CourseUnit u) => u.Num > 1 ? Db.Course[u.Num - 2] : null;
    public static CourseUnit? Next(CourseUnit u) => u.Num < Db.Course.Length ? Db.Course[u.Num] : null;
    public static CourseUnit Current => Db.Course.FirstOrDefault(u => !Complete(u) && Unlocked(u)) ?? Db.Course[^1];

    public static string StepTitle(CourseStep s) => s.Title ?? s.T switch
    {
        "speech" => "Говорение: " + Db.SpeechLessons[s.Id - 1].Title,
        "dialog" => "Диалог: " + Db.Dialogs[s.Id - 1].Title,
        "grammar" => "Грамматика: " + Db.Grammar[s.Id - 1].Title,
        "words" => "Слова: " + s.Topic,
        "kanji" => $"Кандзи {s.Level}: выучить {s.Count}",
        _ => s.T,
    };

    public static string StepIcon(CourseStep s) => s.T switch
    {
        "kana" => "あ", "speech" => "話", "dialog" => "対", "grammar" => "文", "words" => "語", "kanji" => "漢", _ => "・",
    };

    /// <summary>После порции: если шаг ещё не закрыт — подсказываем, сколько осталось.</summary>
    static Action AfterStep(CourseUnit u, int i) => () =>
    {
        if (StepDone(u, i)) Shell.Toast("Шаг пройден!", "合格");
        else
        {
            var s = u.Steps[i];
            int left = s.T == "kanji"
                ? s.Count - Db.KanjiOf(s.Level ?? "N5").Count(k => ProgressStore.Card(k.Id) != null)
                : Math.Min(10, Db.Words.Count(w => w.Topic == s.Topic)) - WordsStarted(s.Topic!);
            Shell.Toast($"Порция выучена! До конца шага осталось {left} — нажми «Продолжить»", "良");
        }
    };

    // ─────────── Итоговый тест юнита ───────────
    public static string ExamKey(CourseUnit u) => "exam:" + u.Id;
    public static bool ExamPassed(CourseUnit u) => F.Contains(ExamKey(u));

    /// <summary>
    /// Экзамен по всему юниту: понемногу из каждого шага (кана, слова темы, грамматика, фразы на слух).
    /// Сдан — от 80%: юнит отмечается «экзамен сдан» и открывается открытка о Японии.
    /// </summary>
    public static QuizSession? Exam(CourseUnit u)
    {
        var rnd = new Random(u.Id * 7919 + DateTime.Today.DayOfYear);
        var qs = ExamQuestions(u, rnd);
        if (qs.Count < 4) return null;
        return new QuizSession($"Экзамен: юнит {u.Num}", qs.OrderBy(_ => rnd.Next()).Take(16), (ok, total) =>
        {
            if (total > 0 && ok * 100 / total >= 80)
            {
                bool first = F.Add(ExamKey(u));
                ProgressStore.AddXp(first ? 30 : 5);
                Shell.Toast(first ? "Экзамен сдан! Новая открытка в коллекции" : "Экзамен снова сдан — отлично!", "合格");
            }
            else Shell.Toast($"Нужно 80% — у тебя {(total == 0 ? 0 : ok * 100 / total)}%. Повтори шаги и попробуй снова", "頑張って");
        });
    }

    /// <summary>
    /// Вопросы экзамена: по 3 из каждого шага. В юнитах из одних шагов каны (или с аудированием в тихом режиме)
    /// вопросов не хватало — экзамен не открывался вовсе; теперь добираем словами и грамматикой уровня.
    /// </summary>
    public static List<QuizQ> ExamQuestions(CourseUnit u, Random rnd)
    {
        var qs = new List<QuizQ>();
        var ruPool = Db.Words.Select(w => w.Ru).ToArray();
        foreach (var s in u.Steps)
            switch (s.T)
            {
                case "kana":
                {
                    bool kata = s.Script == "k";
                    var cells = (s.Rows != null ? s.Rows.SelectMany(r => Kana.BasicGrid[r]).OfType<KanaCell>() : Kana.All.Where(c => c.Group == (s.Group ?? Kana.Basic))).ToList();
                    var romaji = cells.Select(c => c.Romaji).Distinct().ToArray();
                    if (romaji.Length < 4) romaji = Kana.All.Select(c => c.Romaji).Distinct().ToArray();
                    foreach (var c in cells.OrderBy(_ => rnd.Next()).Take(3))
                        qs.Add(new QuizQ { Prompt = kata ? c.Kata : c.Hira, PromptSize = 90, Sub = "Как читается?", Answer = c.Romaji, Options = QuizSession.MakeOptions(c.Romaji, romaji), Speak = c.Hira });
                    break;
                }
                case "words":
                    foreach (var w in Db.Words.Where(w => w.Topic == s.Topic).OrderBy(_ => rnd.Next()).Take(3))
                        qs.Add(new QuizQ { Prompt = w.Jp, Sub = w.Kana != w.Jp ? w.Kana : "Что это значит?", Answer = w.Ru, Options = QuizSession.MakeOptions(w.Ru, ruPool), Speak = w.Kana, Key = w.Id });
                    break;
                case "grammar":
                {
                    var g = Db.Grammar[s.Id - 1];
                    foreach (var q in g.Quiz.OrderBy(_ => rnd.Next()).Take(2))
                        qs.Add(new QuizQ { Prompt = q.Question, PromptSize = 32, Sub = q.Ru, Answer = q.Answer, Options = q.Options.OrderBy(_ => rnd.Next()).ToArray(), OptionsJp = true, Key = $"g:{g.Id}:0" });
                    break;
                }
                case "speech" or "dialog" when !ProgressStore.P.QuietMode:
                {
                    var lines = s.T == "speech" ? Db.SpeechLessons[s.Id - 1].Items.Select(i => (i.Jp, i.Ru)) : Db.Dialogs[s.Id - 1].Lines.Select(l => (l.Jp, l.Ru));
                    var list = lines.ToList();
                    var pool = list.Select(x => x.Ru).Concat(Db.SpeechLessons.SelectMany(l => l.Items).Select(i => i.Ru)).Distinct().ToArray();
                    foreach (var (jp, ru) in list.OrderBy(_ => rnd.Next()).Take(2))
                        qs.Add(new QuizQ { Prompt = "聞いて", PromptSize = 52, Sub = "Что сказали?", SpeakOnShow = true, Speak = jp, Answer = ru, Options = QuizSession.MakeOptions(ru, pool), Explain = jp });
                    break;
                }
            }
        // мало вопросов — добираем: кана юнита (до 6), слова и грамматика того же уровня
        if (qs.Count < 8)
        {
            foreach (var s in u.Steps.Where(x => x.T == "kana"))
            {
                bool kata = s.Script == "k";
                var cells = (s.Rows != null ? s.Rows.SelectMany(r => Kana.BasicGrid[r]).OfType<KanaCell>() : Kana.All.Where(c => c.Group == (s.Group ?? Kana.Basic))).ToList();
                var romaji = cells.Select(c => c.Romaji).Distinct().ToArray();
                if (romaji.Length < 4) romaji = Kana.All.Select(c => c.Romaji).Distinct().ToArray();
                foreach (var c in cells.OrderBy(_ => rnd.Next()).Skip(3).Take(5))
                    qs.Add(new QuizQ { Prompt = kata ? c.Kata : c.Hira, PromptSize = 90, Sub = "Как читается?", Answer = c.Romaji, Options = QuizSession.MakeOptions(c.Romaji, romaji), Speak = c.Hira });
            }
            // ещё вопросы из грамматики и слов самого юнита — без повторов уже заданных
            var asked = qs.Select(q => q.Prompt).ToHashSet();
            foreach (var s in u.Steps.Where(x => x.T == "grammar" && x.Id >= 1 && x.Id <= Db.Grammar.Length))
            {
                var g = Db.Grammar[s.Id - 1];
                foreach (var q in g.Quiz.Where(q => asked.Add(q.Question)).OrderBy(_ => rnd.Next()).Take(2))
                    qs.Add(new QuizQ { Prompt = q.Question, PromptSize = 32, Sub = q.Ru, Answer = q.Answer, Options = q.Options.OrderBy(_ => rnd.Next()).ToArray(), OptionsJp = true, Key = $"g:{g.Id}:0" });
            }
            foreach (var s in u.Steps.Where(x => x.T == "words"))
                foreach (var w in Db.Words.Where(w => w.Topic == s.Topic && asked.Add(w.Jp)).OrderBy(_ => rnd.Next()).Take(2))
                    qs.Add(new QuizQ { Prompt = w.Jp, Sub = w.Kana != w.Jp ? w.Kana : "Что это значит?", Answer = w.Ru, Options = QuizSession.MakeOptions(w.Ru, ruPool), Speak = w.Kana, Key = w.Id });
            // фразы юнита ещё и текстом (прочитай и выбери перевод) — в тихом режиме это единственный вариант
                foreach (var s in u.Steps.Where(x => x.T is "speech" or "dialog"))
                {
                    var lines = (s.T == "speech" ? Db.SpeechLessons[s.Id - 1].Items.Select(i => (i.Jp, i.Ru)) : Db.Dialogs[s.Id - 1].Lines.Select(l => (l.Jp, l.Ru))).ToList();
                    var pool = lines.Select(x => x.Ru).Concat(Db.SpeechLessons.SelectMany(l => l.Items).Select(i => i.Ru)).Distinct().ToArray();
                    foreach (var (jp, ru) in lines.OrderBy(_ => rnd.Next()).Take(3))
                        qs.Add(new QuizQ { Prompt = jp, PromptSize = 34, Sub = "Что это значит?", Answer = ru, Options = QuizSession.MakeOptions(ru, pool), Speak = jp });
                }
            // в крайнем случае — слова уровня (только если иначе экзамена не собрать)
            var level = u.Level is "N5" or "N4" or "N3" or "N2" or "N1" ? u.Level : "N5";
            foreach (var w in Db.WordsOf(level).OrderBy(_ => rnd.Next()).Take(Math.Max(0, 4 - qs.Count)))
                qs.Add(new QuizQ { Prompt = w.Jp, Sub = w.Kana != w.Jp ? w.Kana : "Что это значит?", Answer = w.Ru, Options = QuizSession.MakeOptions(w.Ru, ruPool), Speak = w.Kana, Key = w.Id });
        }
        return qs;
    }

    public static void Launch(CourseUnit u, int i)
    {
        var s = u.Steps[i];
        switch (s.T)
        {
            case "kana":
            {
                bool kata = s.Script == "k";
                IEnumerable<KanaCell> cells = s.Rows != null
                    ? s.Rows.SelectMany(r => Kana.BasicGrid[r]).OfType<KanaCell>()
                    : Kana.All.Where(c => c.Group == (s.Group ?? Kana.Basic));
                var key = KanaKey(u, i);
                var list = cells.ToList();
                Control Quiz() => KanaPage.QuizFor(list, kata, StepTitle(s), (ok, total) =>
                {
                    if (total > 0 && ok * 100 / total >= 80) { F.Add(key); ProgressStore.Notify(); Shell.Toast("Шаг пройден!", "合格"); }
                    else Shell.Toast("Нужно 80% верных ответов — попробуй ещё раз", "頑張って");
                });
                // Впервые — сначала знакомство со всеми знаками (порядок черт, звук), потом квиз
                if (F.Contains(key)) Shell.Open(Quiz());
                else Shell.Open(new LearnSession(StepTitle(s), list.Select(c => LearnItem.From(c, kata)), quiz: Quiz));
                break;
            }
            case "speech": Shell.Open(new SpeechLessonPage(Db.SpeechLessons[s.Id - 1])); break;
            case "dialog": Shell.Open(new DialogPage(Db.Dialogs[s.Id - 1])); break;
            case "grammar": Shell.Open(new GrammarLessonPage(Db.Grammar[s.Id - 1])); break;
            case "words":
            {
                // Порциями по 6: сначала знакомство со всеми, потом проверка только по ним
                var fresh = Db.Words.Where(w => w.Topic == s.Topic && ProgressStore.Card(w.Id) == null).Take(6).ToList();
                if (fresh.Count > 0) Shell.Open(LearnSession.Words("Слова: " + s.Topic, fresh, AfterStep(u, i)));
                else Shell.Open(WordsPage.QuizFor(Db.Words.Where(w => w.Topic == s.Topic).ToList(), 0));
                break;
            }
            case "kanji":
            {
                var fresh = Db.KanjiOf(s.Level ?? "N5").Where(k => ProgressStore.Card(k.Id) == null).Take(5).ToList();
                if (fresh.Count > 0) Shell.Open(LearnSession.Kanji(fresh, AfterStep(u, i)));
                else Shell.Go("kanji");
                break;
            }
        }
    }
}

public sealed class PathPage : UserControl, IPage
{
    public string Title => "Путь обучения";

    // раскрытые главы — на время работы программы; по умолчанию раскрыта только глава с текущим юнитом
    static readonly HashSet<int> Opened = new(), Closed = new();
    static int _scrolledTo;

    public void OnShown()
    {
        var root = new StackPanel { MaxWidth = 860 };
        var units = Db.Course;
        int done = units.Count(Course.Complete);
        root.Children.Add(U.Header("道", "Путь обучения", $"Пройдено {done} из {units.Length} юнитов. В каждом — сначала теория, потом практика."));

        var current = Course.Current;
        Control? currentRow = null;
        // главы — подряд идущие юниты одного уровня (разговорные юниты N5 после N4 — отдельная глава)
        var seen = new HashSet<string>();
        int start = 0;
        while (start < units.Length)
        {
            int end = start;
            while (end + 1 < units.Length && units[end + 1].Level == units[start].Level) end++;
            var chapter = units[start..(end + 1)];
            string name = seen.Add(chapter[0].Level) ? GrammarPage.LevelName(chapter[0].Level) : $"{chapter[0].Level} · разговорная практика";
            bool hasCurrent = chapter.Contains(current);
            int key = start;
            bool open = Opened.Contains(key) || (hasCurrent && !Closed.Contains(key));
            int cdone = chapter.Count(Course.Complete);
            bool lastChapter = end == units.Length - 1;

            var rows = new StackPanel { IsVisible = open };
            void Fill()
            {
                if (rows.Children.Count > 0) return;
                for (int i = 0; i < chapter.Length; i++)
                {
                    var row = UnitRow(chapter[i], chapter[i] == current, i == chapter.Length - 1 && lastChapter);
                    if (chapter[i] == current) currentRow = row;
                    rows.Children.Add(row);
                }
            }
            if (open) Fill();

            var chevron = Art.Glyph("next", 11, U.B("Muted")).Also(g => { g.RenderTransformOrigin = RelativePoint.Center; g.RenderTransform = new RotateTransform(open ? 90 : 0); });
            bool talk = name.Contains("разговорная");
            var lc = TgCover.LevelColor(chapter[0].Level);
            var head = U.Cols("auto", "*", "auto");
            // иероглиф главы на плашке цвета уровня (цвета те же, что у обложек постов)
            head.Children.Add(new Border
            {
                Width = 46, Height = 46, CornerRadius = new CornerRadius(13), Background = new SolidColorBrush(Color.FromArgb(0x2E, lc.R, lc.G, lc.B)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(0x66, lc.R, lc.G, lc.B)), BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Center,
                Child = U.Jp(talk ? "話" : ChapterGlyph(chapter[0].Level), 24, new SolidColorBrush(lc), true).Center().CenterV(),
            });
            Control title = cdone == chapter.Length ? U.Row(8, U.T(name, "H3", 15), Art.Hanko("済", 20)) : U.T(name, "H3", 15);
            head.Children.Add(U.Stack(title,
                U.T(talk ? "Живые фразы и ситуации — говорить, а не только читать" : ChapterAbout(chapter[0].Level), "Muted", 12.5).Also(t => t.TextWrapping = TextWrapping.Wrap).M(0, 2, 0, 0),
                U.T(cdone == chapter.Length ? $"Пройдено · {chapter.Length} {MainView.Plural(chapter.Length, "юнит", "юнита", "юнитов")}" : $"{cdone} из {chapter.Length} {MainView.Plural(chapter.Length, "юнита", "юнитов", "юнитов")}", "Muted", 12, U.B("Faint")).M(0, 2, 0, 0))
                .CenterV().M(14, 0, 10, 0).Col(1));
            head.Children.Add(U.Row(12, new ProgressBar { Width = 110, MinWidth = 0, Height = 4, Maximum = chapter.Length, Value = cdone, Foreground = new SolidColorBrush(lc) }.CenterV(), chevron.CenterV()).CenterV().Col(2));
            var headCard = new Border { Classes = { "Card" }, Padding = new Thickness(14, 12, 16, 12), Margin = new Thickness(0, 10, 0, 6), Child = head, Cursor = Cursors.Hand };
            // лёгкий отсвет цвета уровня слева
            headCard.Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 0, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.FromArgb(0x1C, lc.R, lc.G, lc.B), 0), new GradientStop(Color.FromArgb(0, lc.R, lc.G, lc.B), 0.6) },
            };
            if (hasCurrent) headCard.BorderBrush = new SolidColorBrush(Color.FromArgb(0x70, lc.R, lc.G, lc.B));
            HomePage.Hover(headCard);
            headCard.OnClick(() =>
            {
                bool now = !rows.IsVisible;
                if (now) { Fill(); Opened.Add(key); Closed.Remove(key); } else { Opened.Remove(key); Closed.Add(key); }
                rows.IsVisible = now;
                chevron.RenderTransform = new RotateTransform(now ? 90 : 0);
            });
            root.Children.Add(headCard);
            root.Children.Add(rows);
            start = end + 1;
        }
        Anim.Stagger(root, 30, 0, 30);
        Content = U.Page(new Grid { Children = { root } }.Also(g => root.HorizontalAlignment = HorizontalAlignment.Center));
        // первый показ (или текущий юнит сменился) — к текущему юниту; при возврате «Назад» прокрутку восстанавливает оболочка
        if (currentRow != null && _scrolledTo != current.Id)
        {
            _scrolledTo = current.Id;
            var target = currentRow;
            Dispatcher.UIThread.Post(() => target.BringIntoView(new Rect(0, -120, target.Bounds.Width, target.Bounds.Height + 240)), DispatcherPriority.Loaded);
        }
    }

    static string ChapterGlyph(string level) => level switch { "N4" => "歩", "N3" => "中", "N2" => "上", "N1" => "極", _ => "初" };
    static string ChapterAbout(string level) => level switch
    {
        "N4" => "Повседневные темы, формы глаголов, вежливая речь",
        "N3" => "Связная речь, оттенки смысла, первые настоящие тексты",
        "N2" => "Новости, работа, книжные обороты и сложные конструкции",
        "N1" => "Литература, идиомы, тонкости стиля — свободное владение",
        _ => "Кана, первые слова и фразы, основы грамматики",
    };

    static Control UnitRow(CourseUnit u, bool current, bool last)
    {
        bool complete = Course.Complete(u), unlocked = Course.Unlocked(u);
        int d = Course.DoneCount(u), t = Course.Total(u);
        var g = U.Cols("40", "*");
        // пройденный отрезок пути — цветом уровня
        var line = new Rectangle { Width = 2, Fill = complete ? new SolidColorBrush(TgCover.LevelColor(u.Level)) : U.B("Stroke"), HorizontalAlignment = HorizontalAlignment.Center };

        // закрытый юнит — тонкая строка: длинная лента одинаковых серых карточек только мешала видеть путь
        if (!unlocked)
        {
            var lockNode = new Grid { Width = 40 };
            if (!last) lockNode.Children.Add(line);
            lockNode.Children.Add(new Border
            {
                Width = 18, Height = 18, CornerRadius = new CornerRadius(9), Background = U.B("Surface2"), BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(1),
                VerticalAlignment = VerticalAlignment.Center, Child = new TextBlock { Text = "", FontFamily = U.R<FontFamily>("Icons"), FontSize = 9, Foreground = U.B("Faint") }.Center().CenterV(),
            });
            g.Children.Add(lockNode);
            g.Children.Add(U.Row(10, U.T($"{u.Num}", "Muted", 12.5, U.B("Faint")).Also(x => x.MinWidth = 18), U.T(u.Title, "Body", 14, U.B("Faint")).Also(x => x.TextTrimming = TextTrimming.CharacterEllipsis))
                .CenterV().M(14, 9, 0, 9).Col(1));
            return g;
        }

        // Узел ленты + соединительная линия; пройденный юнит — печать с его иероглифом
        var node = new Grid { Width = 40 };
        if (!last) node.Children.Add(line.Also(r => r.Margin = new Thickness(0, 34, 0, -12)));
        if (complete)
            // «шлёпнуть» один раз — когда печать видна впервые после прохождения
            node.Children.Add(Art.Hanko(TgCover.Glyph(u), 32, stamp: !Shell.TestRun && ProgressStore.P.Flags.Add("stamp:" + u.Id), delay: 250)
                .Also(h => { h.VerticalAlignment = VerticalAlignment.Top; h.HorizontalAlignment = HorizontalAlignment.Center; h.Margin = new Thickness(0, 18, 0, 0); }));
        else
            node.Children.Add(new Border
            {
                Width = 32, Height = 32, CornerRadius = new CornerRadius(16), VerticalAlignment = VerticalAlignment.Top, Margin = new Thickness(0, 18, 0, 0),
                Background = U.B(current ? "Accent" : "Surface2"),
                BorderBrush = U.B("StrokeStrong"), BorderThickness = new Thickness(current ? 0 : 1),
                Child = new TextBlock
                {
                    // у каждого юнита свой иероглиф — тот же, что на обложке поста
                    Text = TgCover.Glyph(u), FontFamily = U.R<FontFamily>("JpSerif"), FontSize = 15, FontWeight = FontWeights.SemiBold,
                    Foreground = current ? new SolidColorBrush(Color.FromRgb(0x14, 0x10, 0x12)) : U.B("Muted"),
                    HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
                },
            });
        g.Children.Add(node);

        var info = U.Cols("*", "auto");
        // действия — одной строкой: на узком экране она целиком уходит под название, а не по кнопке на строку
        var acts = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Left };
        // название переносится: длинное («Как устроен японский») не заезжает под кнопку «Начать»
        var sub = U.T($"Юнит {u.Num} · " + (complete ? "пройден" : $"{d} из {t} шагов"), "Muted", 12.5).M(0, 3, 0, 0);
        sub.TextWrapping = TextWrapping.Wrap;
        info.Children.Add(U.Stack(
            U.T(u.Title, "H3", 15.5).Also(x => x.TextWrapping = TextWrapping.Wrap),
            ProgressStore.P.TgPublished.Contains(u.Id) ? U.Row(8, sub, U.Pill("в канале", U.B("AccentSoft"), U.B("Accent")).M(0, 3, 0, 0)) : sub).CenterV());
        if (current && unlocked) acts.Children.Add(U.Btn(d == 0 ? "Начать" : "Продолжить", () => Shell.Open(new UnitPage(u)), "Primary").CenterV().M(10, 0, 0, 0));
        else if (!complete) acts.Children.Add(new ProgressBar { Width = 90, MinWidth = 0, Maximum = t, Value = d, Height = 4, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), Foreground = U.B("Accent") });
        // пост для канала — у каждого открытого юнита, но только у автора канала (бот подключён или посты уже были);
        // остальным кнопка на каждой строке лишняя — пост открывается со страницы юнита
        if (TgBot.Configured || ProgressStore.P.TgPublished.Count > 0)
        {
        var tg = new Button { Content = Art.MonoIcon("telegram", 15, U.B(ProgressStore.P.TgPublished.Contains(u.Id) ? "Accent" : "Muted")), Classes = { "IconButton" }, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center }
            .Tip($"Пост для Telegram: юнит {u.Num}");
        Avalonia.Automation.AutomationProperties.SetName(tg, $"Пост для Telegram: юнит {u.Num}");
        tg.Click += (_, e) => { e.Handled = true; Shell.Open(new TgPostPage(u)); };
        acts.Children.Add(tg);
        }
        info.Children.Add(acts.Col(1));
        if (current) info.Stackify(10); // телефон: «Продолжить» — под названием, а не сжимает его

        var card = new Border
        {
            Classes = { "Card" }, Padding = new Thickness(18, 14, 14, 14), Margin = new Thickness(12, 8, 0, 8), Child = info, Cursor = Cursors.Hand,
        };
        if (current) card.BorderBrush = U.B("AccentSoft");
        HomePage.Hover(card);
        card.OnClick(() => Shell.OpenFrom(card, new UnitPage(u)));
        g.Children.Add(card.Col(1));
        return g;
    }
}

/// <summary>Юнит: теория → шаги практики (каждый следующий открывается после предыдущего).</summary>
public sealed class UnitPage : UserControl, IPage, IResumable
{
    readonly CourseUnit _u;
    public string ResumeKey => $"unit:{_u.Id}";
    public string ResumeTitle => $"Юнит {_u.Num} · {_u.Title}";
    public string Title => $"Юнит {_u.Num}";
    public UnitPage(CourseUnit u)
    {
        _u = u;
        // окно растянули или сузили через порог — перестраиваем в одну или две колонки
        SizeChanged += (_, _) => { if (Content != null && Wide != _wide) OnShown(); };
    }

    bool _wide;
    /// <summary>Широкое окно (7.4.1): теория слева, практика и итоговый тест — справа, на виду.</summary>
    bool Wide => Bounds.Width >= 1260;

    public void OnShown()
    {
        var u = _u;
        _wide = Wide;
        var root = new StackPanel { MaxWidth = _wide ? 1200 : 760, HorizontalAlignment = HorizontalAlignment.Center };
        var prac = _wide ? new StackPanel() : root;
        root.Children.Add(U.T($"ЮНИТ {u.Num} · {u.Level}", "Overline"));
        // заголовок и «Пост для Telegram» рядом: материал юнита — готовым постом для канала
        var title = U.Cols("*", "auto");
        title.Children.Add(U.T(u.Title, "H1").Also(t => t.TextWrapping = TextWrapping.Wrap).CenterV());
        bool posted = ProgressStore.P.TgPublished.Contains(u.Id);
        var tgb = new Button
        {
            Content = U.Row(8, Art.MonoIcon("telegram", 16, U.B(posted ? "Accent" : "Text")).CenterV(), U.T(posted ? "Пост · опубликован" : "Пост для Telegram", "Body", 13.5, weight: FontWeights.SemiBold).CenterV()),
        }.Tip("Теория, примеры, слова и вопрос со спойлером — готовым постом для канала");
        tgb.Click += (_, _) => Shell.Open(new TgPostPage(u));
        title.Children.Add(tgb.CenterV().M(12, 0, 0, 0).Col(1));
        root.Children.Add(title.Stackify(12).M(0, 4, 0, 18));

        // ─────────── Теория ───────────
        var th = new StackPanel();
        th.Children.Add(U.Row(10, U.Jp("理", 18, U.B("Accent"), true).CenterV(), U.T("Теория", "H2").CenterV()).M(0, 0, 0, 10));
        th.Children.Add(WordClick.Hint().M(0, 0, 0, 12));
        foreach (var para in u.Theory) th.Children.Add(U.T(ProgressStore.P.ShowRomaji ? Reading.WithRomaji(para) : para, "Body", 15).Also(t => t.LineHeight = 25).M(0, 0, 0, 12));
        if (u.Examples.Length > 0)
        {
            th.Children.Add(U.T("ПРИМЕРЫ", "Overline").M(0, 6, 0, 8));
            foreach (var ex in u.Examples) th.Children.Add(ExampleRow(ex));
        }
        bool theoryDone = ProgressStore.P.Flags.Contains(Course.TheoryKey(u));
        if (!theoryDone)
        {
            var ok = U.Btn("Понятно — к практике", () =>
            {
                ProgressStore.P.Flags.Add(Course.TheoryKey(u));
                ProgressStore.AddXp(5);
                OnShown();
            }, "Primary", "");
            ok.HorizontalAlignment = HorizontalAlignment.Left; ok.Margin = new Thickness(0, 10, 0, 0);
            th.Children.Add(ok);
        }
        var theory = U.Card(th, new Thickness(24, 20, 24, 20));
        if (_wide)
        {
            var cols = new Grid { ColumnDefinitions = new ColumnDefinitions("*,24,400") };
            cols.Children.Add(theory.Also(c => c.VerticalAlignment = VerticalAlignment.Top));
            cols.Children.Add(prac.Col(2));
            root.Children.Add(cols);
        }
        else root.Children.Add(theory);

        // ─────────── Практика ───────────
        prac.Children.Add(U.Row(10, U.Jp("練", 18, U.B("Accent"), true).CenterV(), U.T("Практика", "H2").CenterV()).M(0, _wide ? 14 : 24, 0, 10));
        bool prevDone = theoryDone;
        for (int i = 0; i < u.Steps.Length; i++)
        {
            bool done = Course.StepDone(u, i);
            bool open = prevDone || done;
            prac.Children.Add(StepRow(u, i, done, open, isNext: open && !done && prevDone));
            prevDone = done && prevDone;
        }

        // ─────────── Экзамен юнита ───────────
        if (theoryDone)
        {
            bool passed = Course.ExamPassed(u), ready = Course.Complete(u);
            var eg = U.Cols("auto", "*", "auto");
            eg.Children.Add(new Border
            {
                Width = 36, Height = 36, CornerRadius = new CornerRadius(10), Background = U.B(passed ? "GoodSoft" : "AccentSoft"),
                Child = U.Jp(passed ? "合" : "試", 16, U.B(passed ? "Good" : "Accent"), true).Center().CenterV(),
            });
            eg.Children.Add(U.Stack(U.T("Итоговый тест юнита", "H3", 14.5),
                U.T(passed ? "Сдан — открытка уже в коллекции (Прогресс → Открытки)" : ready ? "Вопросы из всех шагов · нужно 80% · открывает открытку о Японии" : "Можно сдать сразу — или после всех шагов", "Muted", 12.5)).CenterV().M(14, 0, 10, 0).Col(1));
            eg.Children.Add(U.Btn(passed ? "Пересдать" : "Сдать", () =>
            {
                if (Course.Exam(u) is { } q) Shell.Open(q);
                else Shell.Toast("Для этого юнита пока мало вопросов — пройди шаги, и тест откроется", "試"); // раньше кнопка просто молчала
            }, ready && !passed ? "Primary" : "").CenterV().Col(2));
            var ec = new Border { Classes = { "Card" }, Padding = new Thickness(14, 12, 12, 12), Margin = new Thickness(0, 8, 0, 8), Child = eg };
            if (ready && !passed) ec.BorderBrush = U.B("Accent");
            prac.Children.Add(ec);
        }

        if (Course.Complete(u) && Course.Next(u) is { } next)
        {
            var nb = U.Btn($"Следующий юнит: {next.Title}", () => { Shell.Back(); Shell.Open(new UnitPage(next)); }, "Primary", "");
            nb.HorizontalAlignment = HorizontalAlignment.Left; nb.Margin = new Thickness(0, 16, 0, 0);
            prac.Children.Add(nb);
        }
        Anim.Stagger(root, 40, 0, 14);
        Content = U.Page(new Grid { Children = { root } });
    }

    static Control ExampleRow(Example ex)
    {
        var g = U.Cols("*", "auto");
        g.Children.Add(U.Stack(U.Ruby(ex.Jp, ex.Kana, 19), U.T(ex.Romaji, "Muted", 13).M(0, 1, 0, 0), U.T(ex.Ru, "Body", 13.5).M(0, 2, 0, 0)));
        g.Children.Add(U.Row(2, U.SpeakBtn(() => ex.Jp, true), U.SpeakBtn(() => ex.Jp)).CenterV().Col(1));
        return new Border { Background = U.B("Surface2"), CornerRadius = new CornerRadius(12), Padding = new Thickness(14, 10, 8, 10), Margin = new Thickness(0, 0, 0, 8), Child = g };
    }

    static Control StepRow(CourseUnit u, int i, bool done, bool open, bool isNext)
    {
        var s = u.Steps[i];
        var g = U.Cols("auto", "*", "auto");
        g.Children.Add(new Border
        {
            Width = 36, Height = 36, CornerRadius = new CornerRadius(10), Background = U.B(done ? "GoodSoft" : isNext ? "AccentSoft" : "Surface2"),
            Child = done
                ? new TextBlock { Text = "", FontFamily = U.R<FontFamily>("Icons"), Foreground = U.B("Good"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                : U.Jp(Course.StepIcon(s), 16, U.B(isNext ? "Accent" : "Muted"), true).Center().CenterV(),
        });
        g.Children.Add(U.Stack(U.T(Course.StepTitle(s), "H3", 14.5, U.B(open ? "Text" : "Faint")).Also(t => t.TextWrapping = TextWrapping.Wrap),
            U.T(done ? "Готово" : !open ? "Сначала пройди предыдущий шаг" : Hint(s), "Muted", 12.5)).CenterV().M(14, 0, 10, 0).Col(1));
        if (open) g.Children.Add(U.Btn(done ? "Повторить" : "Начать", () => Course.Launch(u, i), isNext ? "Primary" : "").CenterV().Col(2));
        var card = new Border { Classes = { "Card" }, Padding = new Thickness(14, 12, 12, 12), Margin = new Thickness(0, 0, 0, 8), Child = g, Opacity = open ? 1 : 0.55 };
        if (isNext) card.BorderBrush = U.B("AccentSoft");
        return card;
    }

    static string Hint(CourseStep s) => s.T switch
    {
        "kana" => "Знакомство со знаками → квиз · нужно 80%",
        "speech" => "Повтори все фразы урока вслух",
        "dialog" => "Сыграй свою роль в сценке",
        "grammar" => "Объяснение + упражнения · нужно 70%",
        "words" => "Знакомство со словами → проверка по ним",
        "kanji" => "Сначала все иероглифы с чертами и примерами, потом проверка",
        _ => "",
    };
}
