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
    const string Flag = "whatsnew-1.1.2";

    static readonly (string icon, string title, string text, Func<Control>? open)[] Items =
    {
        ("telegram", "Своя обложка поста", "Не нравится нарисованная обложка юнита — «Своя картинка» возьмёт любую с компьютера: она уйдёт в пост и в канал. Вернуть нарисованную — одной кнопкой.", () => new TgPostPage(Course.Current)),
        ("write", "Свой текст → урок", "Вставь строчку из аниме, песню или статью — разберу на слова: что знаешь, что новое. Новые — в карточки одной кнопкой.", () => new OwnTextPage()),
        ("headphones", "Аудиоурок в MP3", "Аудиоплеер сохраняет очередь одним файлом: японский, пауза, перевод голосом — слушай на телефоне.", () => new PlayerPage()),
        ("path", "25 новых юнитов", "По пять на каждый уровень N5–N1 — теперь их 80: уроки грамматики с разбором частых ошибок, 285 новых слов с примерами, синонимами и антонимами.", () => new PathPage()),
        ("telegram", "Посты для канала", "Короткий пост теперь про весь юнит, таблица новых слов — проще и чётче, у обложки — иероглиф юнита. Всё уходит в канал одним альбомом.", () => new TgPostPage(Course.Current)),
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
