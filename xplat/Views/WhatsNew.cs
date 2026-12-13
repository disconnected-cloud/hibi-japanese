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
    const string Flag = "whatsnew-1.2";

    static readonly (string icon, string title, string text, Func<Control>? open)[] Items =
    {
        ("sparkle", "Kotodama теперь Hibi · 日々", "«Изо дня в день»: японский складывается из маленьких ежедневных шагов. Новое имя и новая иконка — кошка-дух в кимоно. Прогресс весь на месте.", null),
        ("path", "Печати-ханко и живой путь", "Пройденный юнит получает красную печать со своим иероглифом. У глав — свой иероглиф и цвет уровня, закрытые юниты больше не тянутся лентой.", () => new PathPage()),
        ("brush", "Свои иллюстрации", "86 картинок в японском стиле вместо эмодзи: тории, фонари, онигири, Фудзи. Крупные иероглифы — книжным шрифтом, над кандзи в примерах — фуригана.", null),
        ("voice", "Диктант фраз", "Целая фраза на слух — пишешь каной или латиницей, ошибки подсвечиваются по буквам.", () => Views.TrainersPage.PhraseDictation()),
        ("leaf", "Сезоны на главной", "Зимой снег, весной сакура, летом светлячки, осенью момидзи. Выключается в Оформлении.", null),
        ("telegram", "Своя обложка поста", "«Своя картинка» у обложки юнита — любая картинка с компьютера уйдёт в пост и в канал.", () => new TgPostPage(Course.Current)),
    };

    /// <summary>true — окно показано (тогда другие всплывающие окна в этот запуск не нужны).</summary>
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
        foreach (var (icon, title, text, open) in Items)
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
