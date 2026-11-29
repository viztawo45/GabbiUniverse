using System.Windows;
using System.Windows.Media;

namespace GabbiUniverse;

public sealed class Starfield : FrameworkElement
{
    private readonly Star[] stars;
    private Theme from;
    private Theme to;
    private double transition = 1;

    private sealed record Star(double X, double Y, double Radius, SolidColorBrush Brush, bool Cross);
    private sealed record Palette(Color Edge, Color Base, Color Glow, Color Orbit);
    private static readonly Palette[] Palettes =
    [
        new(Color.FromRgb(7, 9, 22), Color.FromRgb(15, 22, 48), Color.FromRgb(39, 45, 92), Color.FromRgb(108, 124, 206)),
        new(Color.FromRgb(161, 200, 237), Color.FromRgb(191, 222, 247), Color.FromRgb(232, 247, 255), Color.FromRgb(67, 110, 167)),
        new(Color.FromRgb(242, 189, 78), Color.FromRgb(255, 220, 120), Color.FromRgb(255, 241, 171), Color.FromRgb(143, 94, 38))
    ];

    public Starfield()
    {
        var random = new Random(749);
        stars = new Star[330];
        for (var i = 0; i < stars.Length; i++)
        {
            var tint = i % 3 == 0 ? Color.FromRgb(255, 221, 180) : Color.FromRgb(194, 210, 255);
            var bright = i < 14;
            tint.A = (byte)(bright ? 160 : random.Next(22, 139));
            stars[i] = new Star(random.NextDouble(), random.NextDouble(),
                bright ? random.NextDouble() * 2 + 1.8 : random.NextDouble() * 1.05 + .4, Brush(tint), bright);
        }
    }

    internal void SetTheme(Theme previous, Theme next, double progress)
    {
        if (from == previous && to == next && Math.Abs(transition - progress) < .004)
            return;
        from = previous;
        to = next;
        transition = progress;
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var w = ActualWidth;
        var h = ActualHeight;
        var a = Palettes[(int)from];
        var b = Palettes[(int)to];
        var glow = PlanetTexture.Blend(a.Glow, b.Glow, transition);
        var baseColor = PlanetTexture.Blend(a.Base, b.Base, transition);
        var edge = PlanetTexture.Blend(a.Edge, b.Edge, transition);
        var gradient = new RadialGradientBrush
        {
            Center = new Point(.50, .43), GradientOrigin = new Point(.50, .43), RadiusX = .65, RadiusY = .76,
            GradientStops = { new GradientStop(glow, 0), new GradientStop(baseColor, .52), new GradientStop(edge, 1) }
        };
        drawing.DrawRectangle(gradient, null, new Rect(0, 0, w, h));

        var orbit = PlanetTexture.Blend(a.Orbit, b.Orbit, transition);
        var center = new Point(w * .5, h * .43);
        drawing.PushTransform(new RotateTransform(-17, center.X, center.Y));
        var radius = Math.Min(w, h);
        for (var i = 0; i < 4; i++)
        {
            orbit.A = (byte)(i == 1 ? 49 : 25);
            var stroke = new Pen(Brush(orbit), i == 1 ? 1.0 : .7);
            if (to == Theme.Chalk && transition > .5)
                stroke.DashStyle = DashStyles.Dash;
            drawing.DrawEllipse(null, stroke, center, radius * (.42 + i * .09), radius * (.20 + i * .055));
        }
        drawing.Pop();

        foreach (var star in stars)
        {
            var point = new Point(star.X * w, star.Y * h);
            if (star.Cross)
                Sparkle(drawing, point, star.Radius, star.Brush);
            else
                drawing.DrawEllipse(star.Brush, null, point, star.Radius, star.Radius);
        }

        if (to == Theme.Cozy || from == Theme.Cozy)
        {
            var amount = to == Theme.Cozy ? transition : 1 - transition;
            var pen = new Pen(Brush(Color.FromArgb((byte)(75 * amount), 255, 197, 217)), 1.3);
            drawing.DrawEllipse(null, pen, new Point(w * .18, h * .24), 17, 17);
            drawing.DrawEllipse(null, pen, new Point(w * .79, h * .63), 11, 11);
        }
    }

    internal static SolidColorBrush Brush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    internal static void Sparkle(DrawingContext drawing, Point point, double radius, Brush brush)
    {
        var shape = new StreamGeometry();
        using (var pen = shape.Open())
        {
            pen.BeginFigure(new Point(point.X, point.Y - radius), true, true);
            pen.LineTo(new Point(point.X + radius * .22, point.Y - radius * .2), true, false);
            pen.LineTo(new Point(point.X + radius, point.Y), true, false);
            pen.LineTo(new Point(point.X + radius * .22, point.Y + radius * .2), true, false);
            pen.LineTo(new Point(point.X, point.Y + radius), true, false);
            pen.LineTo(new Point(point.X - radius * .22, point.Y + radius * .2), true, false);
            pen.LineTo(new Point(point.X - radius, point.Y), true, false);
            pen.LineTo(new Point(point.X - radius * .22, point.Y - radius * .2), true, false);
        }
        drawing.DrawGeometry(brush, null, shape);
    }
}
