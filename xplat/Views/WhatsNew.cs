using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Matsubakira.Controls;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>«Что нового» — один раз после обновления до новой версии (не новичкам: им хватает знакомства).</summary>
public static class WhatsNew
{
    const string Flag = "whatsnew-1.4";

    static readonly (string icon, string title, string text, Func<Control>? open)[] Items =
    {
        ("grammar", "Правила простыми словами", "Вся теория и все 140 уроков грамматики переписаны заново: без терминов, короткими фразами и сразу с примером.", () => new GrammarPage()),
        U.Phone ? ("dict", "Перевод по нажатию", "Не знаешь слово? В уроке просто нажми на него, в других разделах — нажми и подержи. Снизу появится перевод.", null) :
        ("dict", "Перевод по Ctrl+клику", "Не знаешь слово? Зажми Ctrl и щёлкни по нему — рядом появится перевод. В других программах: выдели японский текст и нажми Ctrl+Alt+J.", null),
        ("learn", "Hibi для Android", "Тот же курс на телефоне. Прогресс переносится файлом: Настройки → Данные.", null),
    };

    /// <summary>true — окно показано (тогда другие всплывающие окна в этот запуск не нужны).</summary>
    public static void MarkSeen() { if (ProgressStore.P.Flags.Add(Flag)) ProgressStore.Notify(); }

    public static bool MaybeShow()
    {
        var p = ProgressStore.P;
        if (!p.Flags.Contains("onboarded") || !p.Flags.Add(Flag)) return false;
        ProgressStore.Notify();
        Show();
        return true;
    }

    public static void Show()
    {
        var sp = new StackPanel { MaxWidth = 640 };
        var head = U.Cols("auto", "*");
        head.Children.Add(Art.Mascot(96, Mood.Joy));
        head.Children.Add(U.Stack(U.Jp("新しくなりました！", 15, U.B("Accent")), U.T($"Что нового в Hibi {Updater.Current.ToString(Updater.Current.Build > 0 ? 3 : 2)}", "H2", 22).Also(t => t.TextWrapping = TextWrapping.Wrap),
            U.T("Коротко о главном — всё уже внутри.", "Muted")).CenterV().M(16, 0, 30, 0).Col(1));
        sp.Children.Add(head.M(0, 0, 0, 14));
        foreach (var (icon, title, text, open) in Items.Where(x => x.icon != "learn" || !U.Phone)) // «есть версия для телефона» — только на компьютере
        {
            var g = U.Cols("auto", "*", "auto");
            g.Children.Add(Art.Icon(icon, 36).Also(i => i.VerticalAlignment = VerticalAlignment.Top));
            var body = U.Stack(U.T(title, "H3", 14.5), U.T(text, "Muted", 12.5).Also(t => t.TextWrapping = TextWrapping.Wrap));
            g.Children.Add(body.M(12, 0, 8, 0).Col(1));
            if (open != null) g.Children.Add(U.Btn("Открыть", () => { Shell.Main.CloseOverlay(); Shell.Open(open()); }, "Ghost").CenterV().Col(2));
            sp.Children.Add(g.M(0, 0, 0, 10));
        }
        sp.Children.Add(U.Btn("Отлично!", Shell.Main.CloseOverlay, "Primary").Also(b => b.HorizontalAlignment = HorizontalAlignment.Right).M(0, 8, 0, 0));
        Shell.Main.ShowOverlay(sp, 700);
    }
}
