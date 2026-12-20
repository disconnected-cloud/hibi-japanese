using Avalonia;
using Matsubakira.Controls;

namespace Matsubakira.Services;

/// <summary>
/// Проверка черты, нарисованной пером или мышью, по эталону KanjiVG (сетка 109×109).
/// Чистая геометрия без UI — поэтому покрыта тестами (StrokeCheckTests).
/// Обе ломаные пересчитываются в N точек на равных расстояниях по длине; дальше
/// отдельно меряются форма (после совмещения центров и размеров), направление,
/// положение центра и длина. Допуски мягкие — новичок пишет криво, но порядок,
/// направление и место черты ловятся.
/// </summary>
public static class StrokeCheck
{
    public const int N = 32;

    public enum Verdict { Ok, Order, Reversed, Shift, Size, Shape }

    /// <summary>Итог: вердикт; Match — номер черты, на которую рисунок похож (для «не тот порядок»); Offset — сдвиг центра рисунка от эталона.</summary>
    public readonly record struct Result(Verdict Kind, int Match, Vector Offset, double Ratio)
    {
        public bool Ok => Kind == Verdict.Ok;
    }

    /// <summary>Сравнение рисунка с одной чертой.</summary>
    public readonly record struct Fit(double Shape, double Back, Vector Offset, double Ratio, double Len);

    // Допуски (единицы сетки 109): подобраны на искажённых чертах KanjiVG, см. StrokeCheckTests
    public static double ShapeTol(double len) => Math.Clamp(3 + 0.035 * len, 4, 6.5);
    public static double PosTol(double len) => Math.Clamp(11 + 0.1 * len, 12, 18);
    static bool SizeOk(Fit f) => f.Len < 20 ? f.Ratio is > 0.25 and < 4 : f.Ratio is > 0.45 and < 2.2;
    // Точку и короткую черту в обратную сторону не ругаем — направление там почти не видно
    const double DirMinLen = 12;

    /// <summary>Ломаная по SVG-пути KanjiVG (кривые Безье разбиты на отрезки).</summary>
    public static Point[] Flatten(string d) => SvgPath.Points(d).ToArray();

    public static double Length(IReadOnlyList<Point> p) { double s = 0; for (int i = 1; i < p.Count; i++) s += Geo.Dist(p[i], p[i - 1]); return s; }

    /// <summary>n точек на равных расстояниях вдоль ломаной (исходный массив не меняется).</summary>
    public static Point[] Resample(IReadOnlyList<Point> p, int n = N)
    {
        var res = new Point[n];
        if (p.Count == 0) return res;
        double total = Length(p);
        if (p.Count == 1 || total < 1e-6) { Array.Fill(res, p[0]); return res; }
        double step = total / (n - 1), walked = 0;
        int seg = 1;
        res[0] = p[0];
        for (int k = 1; k < n - 1; k++)
        {
            double target = k * step;
            // идём по отрезкам, пока не дойдём до нужной длины
            while (seg < p.Count - 1 && walked + Geo.Dist(p[seg - 1], p[seg]) < target) { walked += Geo.Dist(p[seg - 1], p[seg]); seg++; }
            double d = Geo.Dist(p[seg - 1], p[seg]);
            double t = d < 1e-9 ? 0 : Math.Clamp((target - walked) / d, 0, 1);
            res[k] = p[seg - 1] + (p[seg] - p[seg - 1]) * t;
        }
        res[n - 1] = p[^1];
        return res;
    }

    static Point Centroid(Point[] p) { double x = 0, y = 0; foreach (var q in p) { x += q.X; y += q.Y; } return new Point(x / p.Length, y / p.Length); }

    /// <summary>Средний «радиус» точек вокруг центра — мера размера черты.</summary>
    static double Radius(Point[] p, Point c) { double s = 0; foreach (var q in p) s += (q.X - c.X) * (q.X - c.X) + (q.Y - c.Y) * (q.Y - c.Y); return Math.Sqrt(s / p.Length); }

    /// <summary>Сравнить рисунок с эталоном (оба — по N точек).</summary>
    public static Fit Compare(Point[] user, Point[] exp)
    {
        Point cu = Centroid(user), ce = Centroid(exp);
        double ru = Radius(user, cu), re = Radius(exp, ce);
        // Размер выравниваем, но не до конца: слишком большую/маленькую черту ловит отдельная проверка длины
        double s = Math.Clamp(re / Math.Max(ru, 0.5), 0.5, 2);
        double fwd = 0, back = 0;
        for (int i = 0; i < user.Length; i++)
        {
            var u = (user[i] - cu) * s;
            fwd += Dist(u, exp[i] - ce);
            back += Dist(u, exp[^(i + 1)] - ce);
        }
        double len = Length(exp);
        // Размер — по «радиусу», а не по длине пути: дрожащая линия длиннее ровной, но не больше
        return new Fit(fwd / user.Length, back / user.Length, cu - ce, ru / Math.Max(re, 0.5), len);
    }

    static double Dist(Vector a, Vector b) => Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

    /// <summary>Насколько рисунок далёк от черты: 0 — точно, около 1 — на границе допуска.</summary>
    public static double Cost(Fit f) => f.Shape / ShapeTol(f.Len) + f.Offset.Length / PosTol(f.Len);

    /// <summary>Рисунок годится за эту черту: форма, направление, место и длина в допуске.</summary>
    public static bool Fits(Fit f) =>
        f.Shape < ShapeTol(f.Len) && f.Offset.Length < PosTol(f.Len) && SizeOk(f) && (f.Len < DirMinLen || f.Shape <= f.Back);

    /// <summary>
    /// Проверить нарисованную черту (точки в сетке 109) как черту номер index.
    /// strokes — ломаные всех черт знака (например, из Flatten).
    /// </summary>
    public static Result Check(IReadOnlyList<Point> drawn, IReadOnlyList<Point[]> strokes, int index)
    {
        var u = Resample(drawn);
        var fits = strokes.Select(e => Compare(u, Resample(e))).ToArray();
        var cur = fits[index];
        Result R(Verdict v, int match = -1) => new(v, match, cur.Offset, cur.Ratio);

        // Другая черта знака подходит заметно лучше — нарушен порядок (или черта уже написана)
        int other = -1; double best = double.MaxValue;
        for (int j = 0; j < fits.Length; j++)
            if (j != index && Fits(fits[j]) && Cost(fits[j]) < best) { best = Cost(fits[j]); other = j; }
        double cc = Cost(cur);
        bool curFits = Fits(cur);
        if (other >= 0 && best < cc * 0.6 && (!curFits || cc > 0.6)) return R(Verdict.Order, other);
        if (curFits) return R(Verdict.Ok, index);

        double tol = ShapeTol(cur.Len);
        if (cur.Len >= DirMinLen && cur.Back < tol && cur.Back < cur.Shape * 0.75) return R(Verdict.Reversed);
        if (cur.Shape < tol && !SizeOk(cur)) return R(Verdict.Size);
        if (cur.Shape < tol) return R(Verdict.Shift);
        return R(Verdict.Shape);
    }

    /// <summary>Короткая подсказка к ошибке (по-русски, для строки состояния).</summary>
    public static string Hint(Result r, IReadOnlyList<Point[]> strokes, int index) => r.Kind switch
    {
        Verdict.Ok => "Верно!",
        Verdict.Order when r.Match > index => "Не тот порядок — сначала эта черта",
        Verdict.Order => "Эта черта уже есть — теперь следующая",
        Verdict.Reversed => "Черту пишут " + Direction(strokes[index]),
        Verdict.Shift => "Сдвинь " + Where(r.Offset, PosTol(Length(strokes[index]))),
        Verdict.Size => r.Ratio > 1 ? "Черта слишком длинная" : "Черта слишком короткая",
        _ => "Не та форма — посмотри, как идёт черта",
    };

    /// <summary>Главное направление черты: «сверху вниз», «слева направо»…</summary>
    public static string Direction(Point[] s)
    {
        var v = s[^1] - s[0];
        return Math.Abs(v.Y) >= Math.Abs(v.X) ? (v.Y > 0 ? "сверху вниз" : "снизу вверх") : (v.X > 0 ? "слева направо" : "справа налево");
    }

    /// <summary>Куда сдвинуть: рисунок правее эталона → «левее» и т. д.; по второй оси — только если сдвиг заметный.</summary>
    static string Where(Vector off, double tol)
    {
        string h = off.X > 0 ? "левее" : "правее", v = off.Y > 0 ? "выше" : "ниже";
        double ax = Math.Abs(off.X), ay = Math.Abs(off.Y);
        if (ax >= ay) return ay > tol * 0.5 ? $"{h} и {v}" : h;
        return ax > tol * 0.5 ? $"{v} и {h}" : v;
    }
}
