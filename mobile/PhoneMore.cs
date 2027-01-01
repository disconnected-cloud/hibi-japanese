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
/// «Разделы» на телефоне: поиск сверху, крупные плитки по две в ряд, сгруппированные по задаче
/// (учить, практика, читать и слушать), ниже — Telegram-канал и «Я». Всё — в пределах большого пальца.
/// </summary>
public sealed class PhoneMore : UserControl, IPage
{
    public string Title => "Разделы";

    sealed record Entry(string Icon, string Title, string Sub, Action Go);

    static (string group, Entry[] items)[] Groups() => new[]
    {
        ("УЧИТЬ", new Entry[]
        {
            new("kana", "Кана", "Хирагана и катакана", () => Shell.Go("kana")),
            new("words", "Слова", "Карточки и квизы", () => Shell.Go("words")),
            new("kanji", "Кандзи", "Черты и чтения", () => Shell.Go("kanji")),
            new("grammar", "Грамматика", $"{Db.Grammar.Length} уроков N5–N1", () => Shell.Go("grammar")),
        }),
        ("ПРАКТИКА", new Entry[]
        {
            new("trainers", "Тренажёры и игры", "Формы глаголов, числа, JLPT", () => Shell.Go("trainers")),
            new("write", "Прописи", "Пиши пальцем", () => Shell.Open(new WritingPage())),
            new("mytests", "Мои тесты", "Свои наборы слов", () => Shell.Go("mytests")),
            new("journal", "Дневник", "Пиши о своём дне", () => Shell.Go("journal")),
        }),
        ("ГОВОРИТЬ И СЛУШАТЬ", new Entry[]
        {
            new("speech", "Говорение", "Произношение с оценкой", () => Shell.Go("speech")),
            new("dialogs", "Диалоги", "Разговоры по ролям", () => Shell.Go("dialogs")),
            new("quest", "Приключения", "Ситуации в Японии", () => Shell.Go("quests")),
            new("headphones", "Аудиоплеер", "Слушай без экрана", () => Shell.Open(new PlayerPage())),
        }),
        ("ЧИТАТЬ", new Entry[]
        {
            new("books", "Книги", "Тексты с фуриганой", () => Shell.Go("reader")),
            new("write", "Свой текст", "Разбор на слова", () => Shell.Open(new OwnTextPage())),
            new("torii", "Япония", "Культура и обычаи", () => Shell.Go("japan")),
            new("kanji", "Ключи кандзи", "Из чего состоят знаки", () => Shell.Open(new RadicalsPage())),
        }),
    };

    public void OnShown()
    {
        var sp = new StackPanel();
        // поле поиска — кнопка: открывает экран поиска с клавиатурой
        var search = new Border
        {
            Background = U.B("Surface"), BorderBrush = U.B("Stroke"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(24),
            Height = 48, Padding = new Thickness(16, 0), Margin = new Thickness(0, 4, 0, 18),
            Child = U.Row(12, Art.Glyph("search", 20, U.B("Muted")), U.T("Найти раздел, урок или слово", "Body", 15, U.B("Muted")).CenterV()),
        };
        PhoneUi.Tappable(search, () => Shell.Main.OpenPalette());
        sp.Children.Add(search);

        foreach (var (group, items) in Groups())
        {
            sp.Children.Add(U.T(group, "Overline").M(4, 0, 0, 8));
            var grid = new UniformGrid { Columns = 2, Margin = new Thickness(-5, 0, -5, 14) };
            foreach (var e in items) grid.Children.Add(Tile(e));
            sp.Children.Add(grid);
        }
        sp.Children.Add(U.T("TELEGRAM-КАНАЛ", "Overline").M(4, 0, 0, 8));
        sp.Children.Add(PhoneUi.Row("telegram", "Пост юнита", "Текст, обложка и таблица слов — в канал", () => Shell.Open(new TgPostPage(TgAuto.NextUnit ?? Course.Current))).M(0, 0, 0, 8));
        sp.Children.Add(PhoneUi.Row("telegram", "Рубрики", "Слово дня, кандзи дня, викторина", () => Shell.Open(new TgRubricsPage())).M(0, 0, 0, 18));
        sp.Children.Add(U.T("Я", "Overline").M(4, 0, 0, 8));
        sp.Children.Add(PhoneUi.Row("trophy", "Прогресс", "Активность, навыки, испытания", () => Shell.Go("stats")).M(0, 0, 0, 8));
        sp.Children.Add(PhoneUi.Row("settings", "Настройки", "Цель, голос, тема, данные", () => Shell.Go("settings")));
        Content = PhoneUi.Page(sp);
    }

    static Border Tile(Entry e)
    {
        var st = new StackPanel();
        st.Children.Add(Art.Icon(e.Icon, 40).Also(i => i.HorizontalAlignment = HorizontalAlignment.Left));
        st.Children.Add(U.T(e.Title, "H3", 16).Also(t => { t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxLines = 1; }).M(0, 10, 0, 2));
        st.Children.Add(U.T(e.Sub, "Muted", 12.5).Also(t => { t.TextTrimming = TextTrimming.CharacterEllipsis; t.MaxLines = 1; }));
        return PhoneUi.Card(st, e.Go).Also(c => { c.Margin = new Thickness(5); c.Padding = new Thickness(14); });
    }
}
