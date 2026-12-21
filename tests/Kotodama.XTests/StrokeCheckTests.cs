using Avalonia;
using Matsubakira.Services;
using Xunit.Abstractions;
using V = Matsubakira.Services.StrokeCheck.Verdict;

namespace Kotodama.Tests;

/// <summary>
/// Прописи с проверкой: черты «от руки» синтезируются из KanjiVG (поворот, масштаб, сдвиг,
/// плавная дрожь руки, недотянутые концы) — верные должны приниматься, а перевёрнутые,
/// сдвинутые и написанные не в том порядке — ловиться.
/// </summary>
public class StrokeCheckTests(ITestOutputHelper log)
{
    static Point[][] Strokes(string ch) => Db.Strokes(ch)!.Select(StrokeCheck.Flatten).ToArray();

    /// <summary>Черта «рукой новичка»: та же форма, но криво. shift — дополнительный сдвиг всей черты.</summary>
    static Point[] Hand(Point[] s, Random r, Vector shift = default, double wobble = 1.0)
    {
        var src = StrokeCheck.Resample(s, 60);
        double cx = src.Average(p => p.X), cy = src.Average(p => p.Y);
        double ang = (r.NextDouble() * 2 - 1) * 7 * Math.PI / 180, sc = 0.85 + r.NextDouble() * 0.35;
        var off = new Vector((r.NextDouble() * 2 - 1) * 4, (r.NextDouble() * 2 - 1) * 4) + shift;
        double ph1 = r.NextDouble() * 6.3, ph2 = r.NextDouble() * 6.3, f = 1 + r.NextDouble() * 1.5, amp = (1 + r.NextDouble() * 1.2) * wobble;
        // концы: недотянул или перетянул на несколько процентов
        int from = r.Next(0, 3), to = 60 - r.Next(0, 3);
        var res = new List<Point>();
        for (int i = from; i < to; i++)
        {
            double t = i / 59.0;
            double dx = src[i].X - cx, dy = src[i].Y - cy;
            double x = cx + sc * (dx * Math.Cos(ang) - dy * Math.Sin(ang)), y = cy + sc * (dx * Math.Sin(ang) + dy * Math.Cos(ang));
            x += amp * Math.Sin(2 * Math.PI * f * t + ph1) + (r.NextDouble() - 0.5) * 0.6;
            y += amp * Math.Sin(2 * Math.PI * f * t + ph2) + (r.NextDouble() - 0.5) * 0.6;
            res.Add(new Point(x, y) + off);
        }
        return res.ToArray();
    }

    static IEnumerable<string> Sample => new[] { "語", "三", "右", "左", "書", "日", "永", "あ", "の", "ぬ", "ア", "ツ", "シ", "川", "木", "水", "学", "車", "女", "九" }.Where(c => Db.Strokes(c) != null);

    // Весь набор из strokes.json — данные будут пополняться, код не должен рассчитывать на конкретные знаки
    static IEnumerable<string> All => Db.Kanji.Select(k => k.Char).Concat(Kana.All.Select(c => c.Hira)).Concat(Kana.All.Select(c => c.Kata)).Distinct().Where(c => Db.Strokes(c) is { Length: > 0 });

    [Fact]
    public void ExactStrokesAreAccepted()
    {
        foreach (var ch in Sample)
        {
            var s = Strokes(ch);
            for (int i = 0; i < s.Length; i++) Assert.True(StrokeCheck.Check(s[i], s, i).Ok, $"{ch} черта {i + 1}");
        }
    }

    [Fact]
    public void ShakyStrokesAreAccepted()
    {
        var r = new Random(1);
        int ok = 0, n = 0; var bad = new List<string>();
        foreach (var ch in All)
        {
            var s = Strokes(ch);
            for (int i = 0; i < s.Length; i++, n++)
            {
                // дрожь до ±4 единиц (≈12 пикселей на доске 330) — заметно кривая рука с мышью
                var res = StrokeCheck.Check(Hand(s[i], r, wobble: 2), s, i);
                if (res.Ok) ok++; else if (bad.Count < 30) bad.Add($"{ch}#{i + 1}:{res.Kind}");
            }
        }
        log.WriteLine($"принято {ok}/{n} = {100.0 * ok / n:0.0}%  {string.Join(" ", bad)}");
        Assert.True(ok >= n * 0.99, $"принято только {ok} из {n}");
    }

    [Fact]
    public void ReversedStrokesAreRejected()
    {
        var r = new Random(2);
        int caught = 0, n = 0;
        foreach (var ch in All)
        {
            var s = Strokes(ch);
            for (int i = 0; i < s.Length; i++)
            {
                if (StrokeCheck.Length(s[i]) < 15) continue; // точки: направление не проверяем
                n++;
                var res = StrokeCheck.Check(Hand(s[i], r).Reverse().ToArray(), s, i);
                if (res.Kind == V.Reversed) caught++;
                else Assert.False(res.Ok, $"{ch} черта {i + 1} принята задом наперёд");
            }
        }
        log.WriteLine($"«наоборот» распознано {caught}/{n} = {100.0 * caught / n:0.0}%");
        Assert.True(caught >= n * 0.9);
    }

    [Fact]
    public void ReversedHintNamesDirection()
    {
        var s = Strokes("三");
        var res = StrokeCheck.Check(s[0].Reverse().ToArray(), s, 0);
        Assert.Equal(V.Reversed, res.Kind);
        Assert.Equal("Черту пишут слева направо", StrokeCheck.Hint(res, s, 0));
        var t = Strokes("川");
        var down = StrokeCheck.Check(t[1].Reverse().ToArray(), t, 1);
        Assert.Equal("Черту пишут сверху вниз", StrokeCheck.Hint(down, t, 1));
    }

    [Fact]
    public void SwappedOrderIsDetected()
    {
        // 右: сначала ノ, потом 一; 左 — наоборот. Классическая ошибка — написать 一 первой в 右
        var s = Strokes("右");
        var res = StrokeCheck.Check(Hand(s[1], new Random(3)), s, 0);
        Assert.Equal(V.Order, res.Kind);
        Assert.Equal(1, res.Match);
        Assert.Equal("Не тот порядок — сначала эта черта", StrokeCheck.Hint(res, s, 0));

        // По всему набору: следующая черта вместо текущей не засчитывается
        var r = new Random(4);
        int order = 0, wrongOk = 0, n = 0;
        foreach (var ch in All)
        {
            var st = Strokes(ch);
            for (int i = 0; i + 1 < st.Length; i++, n++)
            {
                var x = StrokeCheck.Check(Hand(st[i + 1], r), st, i);
                if (x.Kind == V.Order) order++;
                if (x.Ok) wrongOk++;
            }
        }
        log.WriteLine($"порядок: «не тот порядок» {order}/{n} = {100.0 * order / n:0.0}%, ошибочно принято {wrongOk} ({100.0 * wrongOk / n:0.0}%)");
        Assert.True(order >= n * 0.85);
        Assert.True(wrongOk <= n * 0.05);
    }

    [Fact]
    public void ShiftedStrokeIsFlagged()
    {
        var s = Strokes("三");
        // верхняя черта, но сильно правее: просим сдвинуть левее
        var shifted = s[0].Select(p => p + new Vector(26, 0)).ToArray();
        var res = StrokeCheck.Check(shifted, s, 0);
        Assert.Equal(V.Shift, res.Kind);
        Assert.Equal("Сдвинь левее", StrokeCheck.Hint(res, s, 0));

        var r = new Random(5);
        int flagged = 0, n = 0;
        foreach (var ch in All)
        {
            var st = Strokes(ch);
            for (int i = 0; i < st.Length; i++, n++)
            {
                double a = r.NextDouble() * 2 * Math.PI;
                var x = StrokeCheck.Check(Hand(st[i], r, new Vector(Math.Cos(a), Math.Sin(a)) * 28), st, i);
                if (!x.Ok) flagged++;
            }
        }
        log.WriteLine($"сдвиг на 28: не принято {flagged}/{n} = {100.0 * flagged / n:0.0}%");
        Assert.True(flagged >= n * 0.9);
    }

    [Fact]
    public void ShiftHintCombinesAxes()
    {
        var s = Strokes("三");
        var res = StrokeCheck.Check(s[1].Select(p => p + new Vector(-22, -20)).ToArray(), s, 1);
        Assert.False(res.Ok);
        if (res.Kind == V.Shift) Assert.Equal("Сдвинь правее и ниже", StrokeCheck.Hint(res, s, 1));
    }

    [Fact]
    public void WrongShapeIsRejected()
    {
        // вертикаль вместо горизонтали — на том же месте
        var s = Strokes("十");
        var res = StrokeCheck.Check(s[1], s, 0);
        Assert.False(res.Ok);
        var c = new Point(54, 54);
        var circle = Enumerable.Range(0, 40).Select(i => c + new Vector(Math.Cos(i / 6.0), Math.Sin(i / 6.0)) * 20).ToArray();
        Assert.False(StrokeCheck.Check(circle, s, 0).Ok);
    }

    [Fact]
    public void CornerStrokesNeedTheirCorner()
    {
        // Черты с изломом или сильным изгибом (㇕, フ, し): прямая вместо них и половина черты не засчитываются
        var r = new Random(6);
        int n = 0, chordOk = 0, halfOk = 0;
        foreach (var ch in All)
        {
            var s = Strokes(ch);
            for (int i = 0; i < s.Length; i++)
            {
                Point a = s[i][0], b = s[i][^1]; Vector v = b - a;
                double len = StrokeCheck.Length(s[i]), bend = s[i].Max(p => Math.Abs((p - a).X * v.Y - (p - a).Y * v.X) / Math.Max(v.Length, 1));
                if (len < 20 || bend < 0.25 * len) continue;
                n++;
                var chord = Enumerable.Range(0, 30).Select(k => a + v * (k / 29.0)).ToArray();
                if (StrokeCheck.Check(Hand(chord, r), s, i).Ok) chordOk++;
                if (StrokeCheck.Check(Hand(StrokeCheck.Resample(s[i], 60)[..30], r), s, i).Ok) halfOk++;
            }
        }
        log.WriteLine($"изломы: прямая принята {chordOk}/{n}, половина черты — {halfOk}/{n}");
        Assert.True(chordOk <= n * 0.25 && halfOk <= n * 0.08);
    }

    [Fact]
    public void ResampleKeepsEndsAndSpacing()
    {
        var line = new[] { new Point(0, 0), new Point(10, 0), new Point(10, 10) };
        var p = StrokeCheck.Resample(line, 5);
        Assert.Equal(new Point(0, 0), p[0]);
        Assert.Equal(new Point(10, 10), p[4]);
        Assert.Equal(new Point(10, 0), p[2]);
        Assert.Equal(5, StrokeCheck.Resample(new[] { new Point(3, 3) }, 5).Length); // одна точка — не падает
    }
}
