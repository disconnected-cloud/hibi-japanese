using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>
/// Таблица новых слов юнита картинкой для канала: кандзи, хирагана, латиница, перевод — чёрным на белом.
/// Слов бывает до сотни — режем на картинки по <see cref="PerImage"/> строк (альбом Telegram — до 10 картинок).
/// </summary>
public static class TgWords
{
    public const int W = 1280, PerImage = 15;
    const int RowH = 72, HeadH = 180, FootH = 100;
    /// <summary>Картинка в двойном разрешении (2560 px): Telegram пережимает фото — мелкая кана и латиница остаются чёткими.</summary>
    const double Scale = 2;

    /// <summary>Новые слова юнита — все слова тем из его шагов «Слова», по порядку, без повторов.</summary>
    public static List<Word> Of(CourseUnit u) => u.Steps
        .Where(s => s.T == "words" && s.Topic != null)
        .SelectMany(s => Db.Words.Where(w => w.Topic == s.Topic))
        .DistinctBy(w => w.Id).ToList();

    /// <summary>Слова по картинкам: не больше <see cref="PerImage"/> строк, поровну (34 слова — 12+11+11, а не 15+15+4), до 10 картинок (предел альбома).</summary>
    public static List<List<Word>> Pages(CourseUnit u)
    {
        var ws = Of(u);
        if (ws.Count == 0) return new();
        int n = Math.Min(10, (ws.Count + PerImage - 1) / PerImage);
        var pages = new List<List<Word>>();
        for (int i = 0, at = 0; i < n; i++)
        {
            int size = Math.Min(PerImage, ws.Count / n + (i < ws.Count % n ? 1 : 0));
            pages.Add(ws.GetRange(at, size));
            at += size;
        }
        return pages;
    }

    /// <summary>Перевод для таблицы: первое значение, без учебных пометок, чтобы помещался в строку.</summary>
    public static string Short(string ru)
    {
        var t = System.Text.RegularExpressions.Regex.Replace(ru, @"\s*\([^()]*\)", "").Trim();
        if (t.Length == 0) t = ru.Trim();
        var first = t.Split(';')[0].Trim();
        return first.Length > 0 ? first : t;
    }

    public static Border Build(CourseUnit u, List<Word> words, int page, int pages)
    {
        int h = HeadH + words.Count * RowH + FootH;
        var ui = U.R<FontFamily>("UiFont");
        var jp = U.R<FontFamily>("JpFont");
        IBrush text = Brushes.Black, muted = new SolidColorBrush(Color.Parse("#555555")), line = new SolidColorBrush(Color.Parse("#D0D0D0"));

        var sp = new StackPanel { Margin = new Thickness(60, 50, 60, 0) };
        var head = U.Cols("*", "auto");
        head.Children.Add(new TextBlock { Text = $"{u.Level} · Юнит {u.Num}: {u.Title} — новые слова", FontFamily = ui, FontSize = 34, FontWeight = FontWeight.Bold, Foreground = text, TextTrimming = TextTrimming.CharacterEllipsis });
        if (pages > 1)
            head.Children.Add(new TextBlock { Text = $"{page} / {pages}", FontFamily = ui, FontSize = 26, Foreground = muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(20, 0, 0, 0) }.Col(1));
        sp.Children.Add(head);

        // четыре колонки: кандзи · хирагана · латиница · перевод (у слова без кандзи первая колонка — само слово каной)
        const string cols = "250,250,250,*";
        TextBlock T(string s, FontFamily f, double size, FontWeight? wt = null) =>
            new() { Text = s, FontFamily = f, FontSize = size, Foreground = text, FontWeight = wt ?? FontWeight.Normal, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 16, 0) };
        var list = new StackPanel { Margin = new Thickness(0, 30, 0, 0) };
        var th = U.Cols(cols.Split(','));
        th.Height = 50;
        foreach (var (s, i) in new[] { "Кандзи", "Хирагана", "Латиница", "Перевод" }.Select((s, i) => (s, i)))
            th.Children.Add(T(s, ui, 24, FontWeight.Bold).Also(t => t.Foreground = muted).Col(i));
        list.Children.Add(new Border { BorderBrush = Brushes.Black, BorderThickness = new Thickness(0, 0, 0, 2), Child = th });
        foreach (var w in words)
        {
            var row = U.Cols(cols.Split(','));
            row.Height = RowH;
            row.Children.Add(T(w.HasKanji ? w.Jp : "—", jp, 34, FontWeight.Bold));
            row.Children.Add(T(w.Kana, jp, 30).Col(1));
            row.Children.Add(T(w.Romaji, ui, 28).Col(2));
            row.Children.Add(T(Short(w.Ru), ui, 28).Col(3));
            list.Children.Add(new Border { BorderBrush = line, BorderThickness = new Thickness(0, 0, 0, 1), Child = row });
        }
        sp.Children.Add(list);

        var layers = new Grid();
        layers.Children.Add(sp);
        layers.Children.Add(new TextBlock { Text = "Hibi · японский с нуля", FontFamily = ui, FontSize = 22, Foreground = muted, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(60, 0, 0, 34) });
        return new Border { Width = W, Height = h, ClipToBounds = true, Background = Brushes.White, Child = layers };
    }

    /// <summary>Картинки таблицы в PNG — по одной на страницу слов; пусто, если новых слов в юните нет.</summary>
    public static List<byte[]> Pngs(CourseUnit u)
    {
        var pages = Pages(u);
        return pages.Select((ws, i) => Png(Build(u, ws, i + 1, pages.Count))).ToList();
    }

    static byte[] Png(Border c)
    {
        var size = new Size(c.Width, c.Height);
        c.Measure(size);
        c.Arrange(new Rect(size));
        c.UpdateLayout();
        using var rtb = new RenderTargetBitmap(new PixelSize((int)(size.Width * Scale), (int)(size.Height * Scale)), new Vector(96 * Scale, 96 * Scale));
        rtb.Render(c);
        using var ms = new MemoryStream();
        rtb.Save(ms);
        return ms.ToArray();
    }
}
