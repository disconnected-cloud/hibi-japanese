using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Threading;
using Matsubakira.Services;

namespace Matsubakira.Controls;

/// <summary>
/// Сезонное оформление шапки главной: зимой — снег, весной — лепестки сакуры, летом — светлячки, осенью — листья момидзи.
/// Лёгкое: десятки частиц, ~30 кадров в секунду и только пока элемент на экране; выключается в настройках и в режиме «без анимаций».
/// </summary>
public sealed class SeasonFx : Control
{
    public enum Season { Winter, Spring, Summer, Autumn }

    public static Season Now(DateTime d) => d.Month switch { 12 or 1 or 2 => Season.Winter, >= 3 and <= 5 => Season.Spring, >= 6 and <= 8 => Season.Summer, _ => Season.Autumn };

    // в снимках экранов частиц нет: их положение случайное, сравнение с эталоном не сошлось бы
    public static bool Enabled => ProgressStore.P.SeasonFx && !Anim.Lite && !Shell.TestRun;

    struct P { public double X, Y, Vx, Vy, R, Rot, Spin, Phase; }

    readonly Season _season;
    readonly P[] _p;
    readonly Random _rnd = new();
    DispatcherTimer? _timer;
    long _last;

    static readonly IBrush Snow = new SolidColorBrush(Color.FromArgb(0xD0, 0xFF, 0xFF, 0xFF)).ToImmutable();
    static readonly IBrush Petal = new SolidColorBrush(Color.FromArgb(0xD8, 0xF7, 0xB5, 0xC4)).ToImmutable();
    static readonly IBrush PetalDark = new SolidColorBrush(Color.FromArgb(0xD8, 0xE4, 0x86, 0x9D)).ToImmutable();
    static readonly IBrush Leaf = new SolidColorBrush(Color.FromArgb(0xE0, 0xE5, 0x53, 0x3D)).ToImmutable();
    static readonly IBrush LeafGold = new SolidColorBrush(Color.FromArgb(0xE0, 0xF0, 0xA0, 0x3C)).ToImmutable();
    static readonly IBrush Fly = new SolidColorBrush(Color.FromArgb(0xFF, 0xE8, 0xF5, 0x8A)).ToImmutable();
    static readonly IBrush FlyGlow = new RadialGradientBrush
    {
        GradientStops = { new GradientStop(Color.FromArgb(0x70, 0xE8, 0xF5, 0x8A), 0), new GradientStop(Color.FromArgb(0, 0xE8, 0xF5, 0x8A), 1) },
    }.ToImmutable();
    // лепесток и кленовый лист — в единичном размере, масштабируются при рисовании
    static readonly Geometry PetalGeo = Geometry.Parse("M0,-1 C0.7,-0.8 0.8,0.3 0,1 C-0.8,0.3 -0.7,-0.8 0,-1 Z");
    static readonly Geometry LeafGeo = Geometry.Parse("M0,-1 L0.25,-0.45 L0.75,-0.65 L0.55,-0.15 L1,0.05 L0.5,0.25 L0.6,0.7 L0.1,0.45 L0,1 L-0.1,0.45 L-0.6,0.7 L-0.5,0.25 L-1,0.05 L-0.55,-0.15 L-0.75,-0.65 L-0.25,-0.45 Z");

    public SeasonFx(Season season, int count = 26)
    {
        _season = season;
        IsHitTestVisible = false;
        _p = new P[season == Season.Summer ? count / 2 : count];
        for (int i = 0; i < _p.Length; i++) _p[i] = Spawn(randomY: true);
    }

    P Spawn(bool randomY)
    {
        double w = Math.Max(Bounds.Width, 900), h = Math.Max(Bounds.Height, 320);
        var p = new P { X = _rnd.NextDouble() * w, Y = randomY ? _rnd.NextDouble() * h : -12, Phase = _rnd.NextDouble() * Math.PI * 2, Rot = _rnd.NextDouble() * 360 };
        switch (_season)
        {
            case Season.Winter: p.R = 1.2 + _rnd.NextDouble() * 2.3; p.Vy = 14 + p.R * 7; p.Vx = -4 + _rnd.NextDouble() * 8; break;
            case Season.Spring: p.R = 4 + _rnd.NextDouble() * 3; p.Vy = 16 + _rnd.NextDouble() * 14; p.Vx = 10 + _rnd.NextDouble() * 14; p.Spin = -90 + _rnd.NextDouble() * 180; break;
            case Season.Autumn: p.R = 5 + _rnd.NextDouble() * 4; p.Vy = 18 + _rnd.NextDouble() * 16; p.Vx = -6 + _rnd.NextDouble() * 12; p.Spin = -70 + _rnd.NextDouble() * 140; break;
            default: p.R = 1.6 + _rnd.NextDouble() * 1.2; p.Vx = -8 + _rnd.NextDouble() * 16; p.Vy = -6 + _rnd.NextDouble() * 12; if (!randomY) p.Y = _rnd.NextDouble() * h; break;
        }
        return p;
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        if (!Enabled || Shell.TestRun) return;
        _last = Environment.TickCount64;
        _timer = new DispatcherTimer(TimeSpan.FromMilliseconds(33), DispatcherPriority.Render, (_, _) => Step());
        _timer.Start();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        _timer?.Stop(); _timer = null;
    }

    void Step()
    {
        // окно свёрнуто или скрыто в трей — кадры не нужны
        if (!IsEffectivelyVisible || TopLevel.GetTopLevel(this) is Window { WindowState: WindowState.Minimized } or Window { IsVisible: false }) { _last = Environment.TickCount64; return; }
        long now = Environment.TickCount64;
        double dt = Math.Min(0.1, (now - _last) / 1000.0), t = now / 1000.0;
        _last = now;
        double w = Bounds.Width, h = Bounds.Height;
        for (int i = 0; i < _p.Length; i++)
        {
            ref var p = ref _p[i];
            if (_season == Season.Summer)
            {
                // светлячки бродят и мерцают
                p.Vx += (_rnd.NextDouble() - 0.5) * 30 * dt; p.Vy += (_rnd.NextDouble() - 0.5) * 30 * dt;
                p.Vx = Math.Clamp(p.Vx, -14, 14); p.Vy = Math.Clamp(p.Vy, -10, 10);
                p.X += p.Vx * dt; p.Y += p.Vy * dt;
                if (p.X < -10) p.X = w + 10; else if (p.X > w + 10) p.X = -10;
                if (p.Y < 0 || p.Y > h) p.Vy = -p.Vy;
                continue;
            }
            p.X += (p.Vx + Math.Sin(t * 1.3 + p.Phase) * 10) * dt;
            p.Y += p.Vy * dt;
            p.Rot += p.Spin * dt;
            if (p.Y > h + 14 || p.X > w + 20 || p.X < -20) p = Spawn(randomY: false);
        }
        InvalidateVisual();
    }

    public override void Render(DrawingContext ctx)
    {
        double t = Environment.TickCount64 / 1000.0;
        foreach (var p in _p)
            switch (_season)
            {
                case Season.Winter:
                    ctx.DrawEllipse(Snow, null, new Point(p.X, p.Y), p.R, p.R);
                    break;
                case Season.Summer:
                    double glow = 0.5 + 0.5 * Math.Sin(t * 2.2 + p.Phase);
                    using (ctx.PushOpacity(0.3 + 0.7 * glow))
                    {
                        ctx.DrawEllipse(FlyGlow, null, new Point(p.X, p.Y), p.R * 6, p.R * 6);
                        ctx.DrawEllipse(Fly, null, new Point(p.X, p.Y), p.R, p.R);
                    }
                    break;
                default:
                    var m = Matrix.CreateScale(p.R, p.R * (0.6 + 0.4 * Math.Abs(Math.Cos(t * 1.7 + p.Phase)))) * Matrix.CreateRotation(p.Rot * Math.PI / 180) * Matrix.CreateTranslation(p.X, p.Y);
                    using (ctx.PushTransform(m))
                        ctx.DrawGeometry(_season == Season.Spring ? (p.Phase > Math.PI ? Petal : PetalDark) : (p.Phase > Math.PI ? Leaf : LeafGold), null, _season == Season.Spring ? PetalGeo : LeafGeo);
                    break;
            }
    }
}
