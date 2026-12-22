using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;

namespace Matsubakira.Phone;

/// <summary>
/// Общие правила телефонной раскладки для страниц, общих с компьютером: сетки карточек на 3–4 колонки становятся
/// двух- или одноколоночными, подсказки про клавиатуру убираются из текста.
/// </summary>
public static class PhoneFit
{
    static bool _on;

    public static void Install()
    {
        if (_on) return;
        _on = true;
        Control.LoadedEvent.AddClassHandler<UniformGrid>((g, _) => FitGrid(g), RoutingStrategies.Direct);
        TextBlock.TextProperty.Changed.AddClassHandler<TextBlock>((tb, _) =>
        {
            var t = tb.Text;
            if (t == null || t.Length < 5) return;
            var n = StripKeys(t);
            if (!ReferenceEquals(n, t) && n != t) tb.Text = n;
        });
    }

    /// <summary>Сетка карточек: карточка «значок слева, текст справа» — в одну колонку, «значок сверху» — в две.</summary>
    static void FitGrid(UniformGrid g)
    {
        if (g.Rows > 0 || g.Columns < 3 || g.Tag as string == "keep") return;
        var cards = g.Children.OfType<Border>().Where(b => b.Classes.Contains("Card")).ToList();
        if (cards.Count == 0 || cards.Count < g.Children.Count / 2) return;
        bool wide = cards.Any(c => c.Child is Grid { ColumnDefinitions.Count: >= 2 } cg && cg.ColumnDefinitions[0].Width.IsAuto);
        g.Columns = wide ? 1 : 2;
    }

    static readonly (string from, string to)[] Keys =
    {
        (" · пробел", ""), (" или пробел", ""), (" (или пробел)", ""), ("(или пробел)", ""), (" (пробел)", ""),
        ("Нажми на карточку или пробел", "Нажми на карточку"),
        ("Выбери ответ мышью или клавишами 1–3", "Выбери ответ"),
        ("Enter или «Дальше»", "«Дальше»"),
        ("Enter — пропустить слово", "Пустой ответ — пропустить слово"),
        ("введи слово и нажми Enter", "введи слово и нажми «Добавить»"),
        ("мышью или пером", "пальцем"),
        ("Пиши мышью или пером", "Пиши пальцем"),
        (" мышью", " пальцем"),
    };

    public static string StripKeys(string t)
    {
        // строки-шпаргалки по клавишам («Пробел — говорить · L — слушать») на телефоне не нужны
        if (t.StartsWith("Пробел —") || t.StartsWith("Пробел /")) return "";
        if (!t.Contains("пробел") && !t.Contains("Enter") && !t.Contains("клавиш") && !t.Contains("мышью")) return t;
        foreach (var (a, b) in Keys) t = t.Replace(a, b);
        return t;
    }
}
