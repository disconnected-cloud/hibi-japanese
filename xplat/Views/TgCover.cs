using System.IO;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Matsubakira.Services;

namespace Matsubakira.Views;

/// <summary>
/// Обложка поста юнита — картинка 1280×720 для канала: уровень и номер, название, темы шагов, крупный иероглиф юнита.
/// Чёрным на белом, без украшений: читается в любой теме Telegram.
/// </summary>
public static class TgCover
{
    public const int W = 1280, H = 720;

    /// <summary>Цвет уровня: N5 — сакура, N4 — янтарь, N3 — мята, N2 — индиго, N1 — фиолетовый.</summary>
    public static Color LevelColor(string level) => Color.Parse(level switch
    {
        "N4" => "#F5A524",
        "N3" => "#2EC4A6",
        "N2" => "#6C7CFF",
        "N1" => "#B06CFF",
        _ => "#F07AA0",
    });

    /// <summary>Иероглиф-символ юнита: первый кандзи названия, иначе из примеров, иначе — кана из шагов, иначе 語.</summary>
    public static string Glyph(CourseUnit u)
    {
        foreach (var src in new[] { u.Title }.Concat(u.Examples.Select(e => e.Jp)))
            foreach (var ch in src)
                if (Reading.IsKanji(ch)) return ch.ToString();
        foreach (var src in new[] { u.Title }.Concat(u.Examples.Select(e => e.Jp)))
            foreach (var ch in src)
                if (ch is >= 'ぁ' and <= 'ヿ') return ch.ToString();
        return "語";
    }

    /// <summary>Темы юнита для обложки: названия шагов без служебных приставок, без повторов, до четырёх.</summary>
    public static List<string> Topics(CourseUnit u)
    {
        // шаги «Слова» с техническими названиями наборов («N3 · Прилаг. 1») — одной строкой «Новые слова — 26»
        int words = TgWords.Of(u).Count;
        var list = u.Steps.Where(s => s.T != "words" || !(s.Topic ?? "").Contains('·'))
            .Select(s => Course.StepTitle(s) switch
            {
                var t when t.StartsWith("Диалог: ") => $"Диалог «{t[8..]}»",
                var t => t.Replace("Говорение: ", "").Replace("Грамматика: ", ""),
            })
            .Distinct().Take(4).ToList();
        if (words > 0 && u.Steps.Any(s => s.T == "words" && (s.Topic ?? "").Contains('·')))
            list.Insert(Math.Min(list.Count, 2), $"Новые слова — {words}");
        return list.Take(4).ToList();
    }

    /// <summary>Название без приставки уровня: «N3: кэйго» → «кэйго» (уровень и так на значке).</summary>
    public static string ShortTitle(CourseUnit u) =>
        System.Text.RegularExpressions.Regex.Replace(u.Title, @"^N[1-5]:\s*", "") is { Length: > 0 } t ? char.ToUpper(t[0]) + t[1..] : u.Title;

    /// <summary>Подпись к иероглифу юнита: чтение и значение из кандзи курса (или из слова, если знак — кана).</summary>
    public static (string Reading, string Romaji, string Meaning) GlyphInfo(string glyph)
    {
        if (Db.Kanji.FirstOrDefault(k => k.Char == glyph) is { } k)
        {
            var kun = k.Kun.Split('、', ',')[0].Trim();
            var reading = (kun.Length > 0 ? kun : k.On.Split('、', ',')[0].Trim()).Split('.')[0];
            return (reading, Kana.ToRomaji(reading), TgWords.Short(k.Ru));
        }
        return (glyph, Kana.ToRomaji(glyph), "");
    }

    /// <summary>Простая обложка: белый фон, чёрный текст — уровень и номер, название, темы, иероглиф юнита с чтением.</summary>
    public static Control Build(CourseUnit u)
    {
        var ui = U.R<FontFamily>("UiFont");
        var jp = U.R<FontFamily>("JpFont");
        IBrush text = Brushes.Black, muted = new SolidColorBrush(Color.Parse("#555555"));
        var layers = new Grid();

        var glyph = Glyph(u);
        var (reading, romaji, meaning) = GlyphInfo(glyph);
        var cs = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 90, 0), Width = 320 };
        cs.Children.Add(new TextBlock { Text = glyph, FontFamily = jp, FontSize = 200, FontWeight = FontWeight.Bold, Foreground = text, HorizontalAlignment = HorizontalAlignment.Center });
        if (reading != glyph)
            cs.Children.Add(new TextBlock { Text = reading, FontFamily = jp, FontSize = 32, Foreground = text, HorizontalAlignment = HorizontalAlignment.Center });
        cs.Children.Add(new TextBlock
        {
            Text = romaji + (meaning.Length > 0 ? " — " + meaning : ""), FontFamily = ui, FontSize = 24, Foreground = muted,
            HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0, 6, 0, 0), TextTrimming = TextTrimming.CharacterEllipsis,
        });
        layers.Children.Add(cs);

        var sp = new StackPanel { Margin = new Thickness(90, 80, 480, 0) };
        sp.Children.Add(new TextBlock { Text = $"{u.Level} · Юнит {u.Num}", FontFamily = ui, FontSize = 28, Foreground = muted });
        var title = ShortTitle(u);
        sp.Children.Add(new TextBlock
        {
            Text = title, FontFamily = ui, FontSize = title.Length > 26 ? 52 : 62, FontWeight = FontWeight.Bold, Foreground = text,
            TextWrapping = TextWrapping.Wrap, MaxLines = 3, Margin = new Thickness(0, 14, 0, 26),
        });
        foreach (var t in Topics(u).Take(3))
            sp.Children.Add(new TextBlock { Text = "— " + t, FontFamily = ui, FontSize = 28, Foreground = text, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 0, 0, 10) });
        layers.Children.Add(sp);

        layers.Children.Add(new TextBlock { Text = "Hibi · японский с нуля", FontFamily = ui, FontSize = 24, Foreground = muted, VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(90, 0, 0, 50) });
        return new Border { Width = W, Height = H, ClipToBounds = true, Background = Brushes.White, Child = layers };
    }

    /// <summary>Своя картинка юнита, выбранная с компьютера: заменяет нарисованную обложку везде — превью, бот, сохранение.</summary>
    public static string CustomPath(CourseUnit u) => System.IO.Path.Combine(ProgressStore.Folder, "covers", u.Id + ".png");
    public static bool HasCustom(CourseUnit u) => File.Exists(CustomPath(u));

    /// <summary>Поставить свою картинку (любой формат, который читает Avalonia) — хранится PNG не шире 1920 px; null — вернуть нарисованную.</summary>
    public static void SetCustom(CourseUnit u, string? file)
    {
        var path = CustomPath(u);
        if (file == null) { File.Delete(path); return; }
        using var src = new Bitmap(file);
        using var scaled = src.PixelSize.Width > 1920 ? src.CreateScaledBitmap(new PixelSize(1920, src.PixelSize.Height * 1920 / src.PixelSize.Width)) : null;
        Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path)!);
        (scaled ?? src).Save(path);
    }

    /// <summary>Обложка в PNG: своя картинка, если выбрана, иначе рисуем (вне окна: измеряем и раскладываем сами, растр 1280×720).</summary>
    public static byte[] Png(CourseUnit u)
    {
        if (HasCustom(u)) return File.ReadAllBytes(CustomPath(u));
        var c = Build(u);
        c.Measure(new Size(W, H));
        c.Arrange(new Rect(0, 0, W, H));
        c.UpdateLayout();
        using var rtb = new RenderTargetBitmap(new PixelSize(W, H), new Vector(96, 96));
        rtb.Render(c);
        using var ms = new MemoryStream();
        rtb.Save(ms);
        return ms.ToArray();
    }
}
