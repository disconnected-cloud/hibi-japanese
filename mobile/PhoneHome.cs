using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Matsubakira.Controls;
using Matsubakira.Services;
using Matsubakira.Views;

namespace Matsubakira.Phone;

/// <summary>
/// Главная на телефоне: одна колонка под большой палец. Сверху — главное действие «Учиться» на всю ширину,
/// ниже — цель дня, счётчики, слово дня, активность и факт о Японии.
/// </summary>
public sealed class PhoneHome : UserControl, IPage
{
    public string Title => "Hibi";

    public void OnShown() => Content = PhoneUi.Page(Build());

    Control Build()
    {
        var p = ProgressStore.P;
        var root = new StackPanel { Spacing = 14 };

        // ─────────── Приветствие и главное действие ───────────
        var (jpGreet, ruGreet) = (Shell.TestRun ? 12 : DateTime.Now.Hour) switch
        {
            < 5 => ("こんばんは", "Доброй ночи"),
            < 11 => ("おはようございます", "Доброе утро"),
            < 18 => ("こんにちは", "Добрый день"),
            _ => ("こんばんは", "Добрый вечер"),
        };
        var u = Course.Current;
        int d = Course.DoneCount(u), t = Course.Total(u);
        int due = ProgressStore.DueCount();
        bool studied = p.Flags.Contains("study:" + DateTime.Today.ToString("yyyy-MM-dd"));
        bool resume = !studied && StudyPage.HasPaused;
        var plan = StudyPage.PlanCached(Math.Clamp(p.StudyMode, 0, 2));
        string say = due >= 10 ? $"На повторение {due} {MainView.Plural(due, "карточка", "карточки", "карточек")} — пара минут, и память свежая!"
            : p.Streak >= 3 ? $"Уже {p.Streak} {MainView.Plural(p.Streak, "день", "дня", "дней")} подряд! すごい！"
            : d == 0 ? "Новый юнит! Сначала объясню, потом потренируемся."
            : "Продолжим с того места, где остановились?";
        var mood = due >= 10 ? Mood.Think : p.Streak >= 3 ? Mood.Joy : Mood.Happy;

        var hero = new StackPanel();
        var top = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        top.Children.Add(U.Stack(U.Jp(jpGreet, 14, U.B("Accent")), U.T(ruGreet, "H1", 26).M(0, 2, 0, 8),
            new Border
            {
                Background = U.B("Surface"), CornerRadius = new CornerRadius(14, 14, 14, 4), Padding = new Thickness(12, 8),
                BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(1), HorizontalAlignment = HorizontalAlignment.Left,
                Child = U.T(say, "Body", 14).Also(x => { x.TextWrapping = TextWrapping.Wrap; x.LineHeight = 20; }),
            }).CenterV());
        if (!p.HideMascot) top.Children.Add(Art.Mascot(112, mood).Also(m => { m.VerticalAlignment = VerticalAlignment.Bottom; m.Margin = new Thickness(6, 0, -6, -18); }).Col(1));
        hero.Children.Add(top);

        hero.Children.Add(U.T(studied ? "СЕССИЯ НА СЕГОДНЯ ВЫПОЛНЕНА ✓" : resume ? "СЕССИЯ НА ПАУЗЕ" : "СЕССИЯ НА СЕГОДНЯ", "Overline").M(0, 18, 0, 0));
        hero.Children.Add(U.T(studied ? "Можно закрепить ещё раз" : $"{plan.Count} {MainView.Plural(plan.Count, "шаг", "шага", "шагов")} · около {plan.Sum(x => x.Minutes)} мин", "H2", 18).M(0, 2, 0, 8));
        var chips = new WrapPanel();
        foreach (var st in plan)
            chips.Children.Add(new Border
            {
                Background = U.B("Surface"), BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(12),
                Padding = new Thickness(6, 4, 10, 4), Margin = new Thickness(0, 0, 6, 6),
                Child = U.Row(6, Art.Icon(st.Icon, 20), U.T(st.Title, "Body", 13).CenterV()),
            });
        hero.Children.Add(chips);
        hero.Children.Add(PhoneUi.BigBtn(studied ? "Ещё сессия" : resume ? "Продолжить сессию" : "Учиться", StudyPage.Start, primary: true).M(0, 8, 0, 0));
        if (Resume.Opener() is { } reopen && p.LastPlaceTitle.Length > 0)
            hero.Children.Add(PhoneUi.BigBtn("Продолжить: " + p.LastPlaceTitle, () => Shell.Open(reopen())).M(0, 8, 0, 0));
        var two = new Grid { ColumnDefinitions = new ColumnDefinitions("*,8,*"), Margin = new Thickness(0, 8, 0, 0) };
        two.Children.Add(PhoneUi.BigBtn($"Юнит {u.Num} · {d}/{t}", () => { Shell.Go("path"); Shell.Open(new UnitPage(u)); }));
        two.Children.Add(PhoneUi.BigBtn(due > 0 ? $"Повторить · {due}" : "Повтор", () => Shell.Go("review")).Col(2));
        hero.Children.Add(two);

        root.Children.Add(new Border
        {
            CornerRadius = new CornerRadius(22), ClipToBounds = true, BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(1), Padding = new Thickness(16, 16, 16, 16),
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(((ISolidColorBrush)U.B("Surface")).Color, 0), new GradientStop(((ISolidColorBrush)U.B("AccentSoft")).Color, 1) },
            },
            Child = hero,
        });

        // ─────────── Цель дня и уровень ───────────
        int lvl = ProgressStore.Level, from = ProgressStore.XpForLevel(lvl), to = ProgressStore.XpForLevel(lvl + 1);
        var goal = new ProgressBar { Height = 8, MinHeight = 8, CornerRadius = new CornerRadius(4), Maximum = Math.Max(1, p.DailyGoal), Value = Math.Min(p.DailyGoal, ProgressStore.TodayXp), Foreground = U.B("Gold") };
        var xp = new ProgressBar { Height = 8, MinHeight = 8, CornerRadius = new CornerRadius(4), Maximum = Math.Max(1, to - from), Value = p.Xp - from, Margin = new Thickness(0, 6, 0, 0) };
        var gHead = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto") };
        gHead.Children.Add(U.Row(6, Art.Icon("flame", 26), U.T($"{p.Streak} {MainView.Plural(p.Streak, "день", "дня", "дней")}", "H3", 16).CenterV()));
        gHead.Children.Add(U.T($"Ур. {lvl}", "Muted", 13).CenterV().Col(2));
        var gRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), Margin = new Thickness(0, 12, 0, 6) };
        gRow.Children.Add(U.T("Цель дня", "Muted", 13));
        gRow.Children.Add(U.T($"{ProgressStore.TodayXp} / {p.DailyGoal} XP", "Muted", 13).Col(1));
        root.Children.Add(PhoneUi.Card(U.Stack(gHead, gRow, goal, xp), () => Shell.Go("stats")));

        // ─────────── Счётчики 2×2 ───────────
        int wordsKnown = Db.Words.Count(w => ProgressStore.Card(w.Id)?.Reps > 0);
        int kanjiKnown = Db.Kanji.Count(k => ProgressStore.Card(k.Id)?.Reps > 0);
        var stats = new UniformGrid { Columns = 2, Margin = new Thickness(-5) };
        stats.Children.Add(Stat("Юниты", Db.Course.Count(Course.Complete), $"из {Db.Course.Length}", "Gold", "path"));
        stats.Children.Add(Stat("Грамматика", p.GrammarDone.Count, $"из {Db.Grammar.Length}", "Accent", "grammar"));
        stats.Children.Add(Stat("Слова", wordsKnown, "в изучении", "Info", "words"));
        stats.Children.Add(Stat("Кандзи", kanjiKnown, $"из {Db.Kanji.Length}", "Good", "kanji"));
        root.Children.Add(stats);

        // ─────────── Слово дня ───────────
        var w = WordOfDay.Today ?? Db.Words[DateTime.Today.DayOfYear % Db.Words.Length];
        var wHead = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        wHead.Children.Add(U.T("СЛОВО ДНЯ", "Overline").CenterV());
        wHead.Children.Add(U.SpeakBtn(() => w.Kana).Col(1));
        var wBody = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
        wBody.Children.Add(U.Jp(w.Jp, 40, null, true).Also(x => x.TextWrapping = TextWrapping.NoWrap).CenterV());
        wBody.Children.Add(U.Stack(U.Jp(w.Kana, 15, U.B("Accent")), U.T(w.Romaji, "Muted", 13), U.T(WordOfDay.CleanRu(w.Ru), "H3", 16).Also(x => { x.TextWrapping = TextWrapping.Wrap; x.MaxLines = 3; })).CenterV().M(16, 0, 0, 0).Col(1));
        root.Children.Add(PhoneUi.Card(U.Stack(wHead, wBody.M(0, 4, 0, 0)), () => WordOfDay.Show(force: true)));

        // ─────────── Активность ───────────
        root.Children.Add(PhoneUi.Card(Activity(), () => Shell.Go("stats")));

        // ─────────── Факт о Японии ───────────
        var facts = JapanPage.All.SelectMany(a => a.Facts.Select(f => (a, f))).ToArray();
        if (facts.Length > 0)
        {
            var (fa, ff) = facts[(DateTime.Today.DayOfYear * 7) % facts.Length];
            var jf = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,*") };
            jf.Children.Add(Art.Icon("torii", 40).Also(i => i.VerticalAlignment = VerticalAlignment.Top));
            jf.Children.Add(U.Stack(U.T("ЯПОНИЯ · ФАКТ ДНЯ", "Overline"), U.T(ff, "Body", 14).M(0, 4, 0, 0), U.T(fa.Title + " →", "Body", 13, U.B("Accent")).M(0, 6, 0, 0)).M(14, 0, 0, 0).Col(1));
            root.Children.Add(PhoneUi.Card(jf, () => Shell.Open(new ArticlePage(fa))));
        }
        return root;
    }

    static Border Stat(string label, int value, string unit, string color, string go)
    {
        var num = U.T(value.ToString(), "H1", 26, U.B(color));
        var sp = U.Stack(U.T(label, "Muted", 13), U.Row(6, num, U.T(unit, "Muted", 12).CenterV().M(0, 6, 0, 0)).M(0, 2, 0, 0));
        return PhoneUi.Card(sp, () => Shell.Go(go)).Also(c => { c.Margin = new Thickness(5); c.Padding = new Thickness(14, 12); });
    }

    static Control Activity()
    {
        // столько недель, сколько помещается в ширину экрана — клетки не мельчат
        int weeks = Math.Clamp((int)((MainView.ScreenWidth - 64) / 21), 10, 20);
        var sp = new StackPanel();
        var h = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        h.Children.Add(U.T("Активность", "H3", 16));
        h.Children.Add(U.T($"{weeks} недель", "Muted", 12).CenterV().Col(1));
        sp.Children.Add(h);
        var grid = new UniformGrid { Rows = 7, Columns = weeks, HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 10, 0, 0) };
        var start = DateTime.Today.AddDays(-(weeks * 7 - 1) - ((int)DateTime.Today.DayOfWeek + 6) % 7 + 6);
        var accent = ((ISolidColorBrush)U.B("Accent")).Color;
        var cells = new Border[7, weeks];
        for (int w = 0; w < weeks; w++)
            for (int d = 0; d < 7; d++)
            {
                var day = start.AddDays(w * 7 + d);
                int xp = ProgressStore.P.History.TryGetValue(day.ToString("yyyy-MM-dd"), out var x) ? x : 0;
                byte a = xp == 0 ? (byte)0 : xp < 20 ? (byte)70 : xp < 50 ? (byte)140 : (byte)230;
                cells[d, w] = new Border
                {
                    Width = 17, Height = 17, Margin = new Thickness(2), CornerRadius = new CornerRadius(4),
                    Background = day > DateTime.Today ? Brushes.Transparent : xp == 0 ? U.B("Surface2") : new SolidColorBrush(Color.FromArgb(a, accent.R, accent.G, accent.B)),
                };
            }
        for (int d = 0; d < 7; d++) for (int w = 0; w < weeks; w++) grid.Children.Add(cells[d, w]);
        sp.Children.Add(grid);
        return sp;
    }
}
