using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Shapes;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>
/// Таблица новых слов юнита картинкой для канала: кандзи, кана, латиница, перевод.
/// Слов бывает до сотни — режем на картинки по <see cref="PerImage"/> строк (альбом Telegram — до 10 картинок).
/// Цвета, как у обложки, свои: картинка живёт в Telegram.
/// </summary>
public static class TgWords
{
    public const int W = 1280, PerImage = 15;
    const int RowH = 70, HeadH = 190, FootH = 96;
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
        var c = TgCover.LevelColor(u.Level);
        int h = HeadH + words.Count * RowH + FootH;
        var ui = U.R<FontFamily>("UiFont");
        var jp = U.R<FontFamily>("JpFont");
        IBrush text = Brushes.White, muted = new SolidColorBrush(Color.Parse("#9C99A8")), accent = new SolidColorBrush(c);

        var root = new Border
        {
            Width = W, Height = h, ClipToBounds = true,
            Background = new LinearGradientBrush
            {
                StartPoint = new RelativePoint(0, 0, RelativeUnit.Relative), EndPoint = new RelativePoint(1, 1, RelativeUnit.Relative),
                GradientStops = { new GradientStop(Color.Parse("#131118"), 0), new GradientStop(Color.Parse("#18151E"), 1) },
            },
        };
        var layers = new Grid();
        layers.Children.Add(new Border { Width = 10, Background = accent, HorizontalAlignment = HorizontalAlignment.Left });

        var sp = new StackPanel { Margin = new Thickness(70, 54, 70, 0) };
        var head = U.Cols("*", "auto");
        head.Children.Add(new StackPanel
        {
            Children =
            {
                new TextBlock { Text = $"{u.Level} · ЮНИТ {u.Num} · НОВЫЕ СЛОВА", FontFamily = ui, FontSize = 20, FontWeight = FontWeight.Bold, Foreground = accent, LetterSpacing = 1.5 },
                new TextBlock { Text = u.Title, FontFamily = ui, FontSize = 40, FontWeight = FontWeight.Bold, Foreground = text, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 6, 0, 0) },
            },
        });
        if (pages > 1)
            head.Children.Add(new TextBlock { Text = $"{page} / {pages}", FontFamily = ui, FontSize = 24, Foreground = muted, VerticalAlignment = VerticalAlignment.Top }.Col(1));
        sp.Children.Add(head);

        // три колонки без шапки и полос: слово и его чтение каной · латиница · перевод — читается с одного взгляда
        const string cols = "440,260,*";
        var list = new StackPanel { Margin = new Thickness(0, 26, 0, 0) };
        IBrush line = new SolidColorBrush(Color.FromArgb(0x1E, 0xFF, 0xFF, 0xFF)), ru = new SolidColorBrush(Color.Parse("#E4E2EA"));
        for (int r = 0; r < words.Count; r++)
        {
            var w = words[r];
            var row = U.Cols(cols.Split(','));
            row.Height = RowH;
            TextBlock T(string s, FontFamily f, double size, IBrush fg, FontWeight? wt = null, FontStyle st = FontStyle.Normal) =>
                new TextBlock { Text = s, FontFamily = f, FontSize = size, Foreground = fg, FontWeight = wt ?? FontWeight.Normal, FontStyle = st, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
            var word = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            word.Children.Add(T(w.Jp, jp, 34, text, FontWeight.Bold));
            if (w.HasKanji) word.Children.Add(T(w.Kana, jp, 21, muted).Also(t => t.Margin = new Thickness(14, 4, 0, 0)));
            row.Children.Add(word);
            row.Children.Add(T(w.Romaji, ui, 25, accent, null, FontStyle.Italic).Col(1));
            row.Children.Add(T(Short(w.Ru), ui, 26, ru).Col(2));
            list.Children.Add(new Border { BorderBrush = line, BorderThickness = new Thickness(0, r == 0 ? 0 : 1, 0, 0), Child = row });
        }
        sp.Children.Add(list);
        layers.Children.Add(sp);

        var brand = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(70, 0, 0, 30) };
        brand.Children.Add(new TextBlock { Text = "言霊", FontFamily = U.R<FontFamily>("JpSerif"), FontSize = 28, Foreground = accent, VerticalAlignment = VerticalAlignment.Center });
        brand.Children.Add(new TextBlock { Text = "Kotodama · японский с нуля", FontFamily = ui, FontSize = 20, Foreground = muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) });
        layers.Children.Add(brand);
        layers.Children.Add(new Rectangle { Height = 1, Fill = new SolidColorBrush(Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF)), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(70, 0, 70, FootH - 10) });

        root.Child = layers;
        return root;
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
