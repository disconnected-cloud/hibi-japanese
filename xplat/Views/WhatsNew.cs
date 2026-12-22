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
    const string Flag = "whatsnew-1.3";

    static readonly (string icon, string title, string text, Func<Control>? open)[] Items =
    {
        ("kanji", "Все 2136 кандзи дзёё", "Было 580 — стало 2146: весь школьный список, у каждого знака русское значение, два слова-примера и порядок черт.", () => new KanjiPage()),
        ("write", "Прописи с проверкой", "Пиши мышью или пером — приложение сверит порядок, направление, форму и место каждой черты и подскажет, что не так. Режим «По памяти» — без контура.", () => new WritingPage()),
        ("dict", "Всплывающий словарь", "Выдели японский текст в любой программе — браузере, PDF, игре, Telegram — и нажми Ctrl+Alt+J: рядом появится разбор по словам.", null),
        ("target", "Мои тесты", "Свои наборы слов: введи слово кандзи, каной, латиницей или по-русски — чтение и перевод подставятся сами. Карточки, выбор ответа, ввод.", () => new MyTestsPage()),
        ("books", "15 новых текстов", "Адаптированные повести и рассказы N4–N2: «Подработка в конбини», «Поездка в Киото» и другие — теперь 60 текстов.", null),
        ("words", "Больше слов N2 и N1", "+560 слов с примерами, исправлены тесты грамматики, переводы и чтения.", null),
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
