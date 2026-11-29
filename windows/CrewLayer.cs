using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GabbiUniverse;

internal sealed class CrewFlight
{
    private readonly Random random = new();
    private double nextLaunch;
    private int portrait = -1;

    public CrewFlight()
    {
        var folder = Path.Combine(AppContext.BaseDirectory, "Assets", "Crew");
        Portraits = Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "*.jpg").OrderBy(path => path).Select(Load).OfType<BitmapSource>().ToArray()
            : [];
        random.Shuffle(Portraits);
        nextLaunch = NextInterval();
    }

    public BitmapSource[] Portraits { get; }
    public double LaunchTime { get; private set; } = double.NegativeInfinity;
    public BitmapSource? Pilot => Portraits.Length == 0 || portrait < 0 ? null : Portraits[portrait % Portraits.Length];

    public BitmapSource? Astronaut(double time, int slot)
    {
        var turn = (long)(time / 10) * 3 + slot;
        return Portraits.Length == 0 ? null : Portraits[turn % Portraits.Length];
    }

    public void Advance(double time)
    {
        if (time < nextLaunch)
            return;
        LaunchTime = nextLaunch;
        nextLaunch += NextInterval();
        portrait++;
    }

    private double NextInterval() => 15 + random.NextDouble() * 5;

    private static BitmapSource? Load(string path)
    {
        try
        {
            using var source = File.OpenRead(path);
            var image = new BitmapImage();
            image.BeginInit();
            image.CacheOption = BitmapCacheOption.OnLoad;
            image.StreamSource = source;
            image.EndInit();
            image.Freeze();
            return image;
        }
        catch (Exception error) when (error is IOException or FileFormatException or NotSupportedException)
        {
            return null;
        }
    }
}

public sealed class CrewLayer : FrameworkElement
{
    private static readonly Brush White = Starfield.Brush(Color.FromRgb(248, 246, 255));
    private static readonly Brush Lavender = Starfield.Brush(Color.FromRgb(187, 179, 253));
    private static readonly Brush Coral = Starfield.Brush(Color.FromRgb(244, 115, 126));
    private static readonly Brush Gold = Starfield.Brush(Color.FromRgb(255, 208, 95));
    private static readonly Brush Blue = Starfield.Brush(Color.FromRgb(109, 204, 235));
    private static readonly Brush Ink = Starfield.Brush(Color.FromRgb(39, 40, 74));
    private static readonly Pen Outline = new(Ink, 1.6);
    private CrewFlight? crew;
    private double time;
    private bool rocket;
    private Point target;
    private double radius;

    internal void Pose(CrewFlight flight, double seconds, bool isRocket = false, Point planet = default, double bodyRadius = 0)
    {
        (crew, time, rocket, target, radius) = (flight, seconds, isRocket, planet, bodyRadius);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        if (crew is null || ActualWidth < 1 || ActualHeight < 1)
            return;
        if (rocket)
        {
            var age = time - crew.LaunchTime;
            if (age is >= 0 and < 6.8)
                DrawRocket(drawing, age, crew.Pilot);
            return;
        }

        var scale = Math.Clamp(ActualHeight / 420, .62, 1.18);
        for (var i = 0; i < 3; i++)
        {
            var phase = time * (.32 + .034 * i) + i * 1.95;
            var point = new Point(ActualWidth * ((i == 0 ? .17 : i == 1 ? .83 : .50) + (i == 2 ? .26 : .06) * Math.Sin(phase)),
                ActualHeight * ((i == 0 ? .30 : i == 1 ? .42 : .87) + .08 * Math.Cos(phase * 1.34)));
            drawing.PushTransform(new TranslateTransform(point.X, point.Y));
            drawing.PushTransform(new RotateTransform(20 * Math.Sin(phase)));
            drawing.PushTransform(new ScaleTransform(scale, scale));
            drawing.PushOpacity(.88);
            DrawAstronaut(drawing, crew.Astronaut(time, i), i);
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
            drawing.Pop();
        }
    }

    private void DrawRocket(DrawingContext drawing, double age, BitmapSource? portrait)
    {
        var rx = radius + 34;
        var ry = Math.Max(26, radius * .55 + 18);
        Point Orbit(double angle) => target + new Vector(rx * Math.Cos(angle), ry * Math.Sin(angle));
        Point Path(double at)
        {
            var gate = Orbit(Math.PI);
            if (at < 1.45)
                return Curve(new Point(-48, gate.Y - 55), gate - new Vector(0, 36), gate, at / 1.45);
            if (at <= 5.15)
                return Orbit(Math.PI - Math.Tau * (at - 1.45) / 3.7);
            return Curve(gate, gate + new Vector(0, 45), new Point(-48, gate.Y + 70), (at - 5.15) / 1.65);
        }

        var point = Path(age);
        var ahead = Path(age + .01) - Path(age - .01);
        drawing.PushTransform(new TranslateTransform(point.X, point.Y));
        drawing.PushTransform(new RotateTransform(Math.Atan2(ahead.Y, ahead.X) * 180 / Math.PI + 90));
        drawing.PushTransform(new ScaleTransform(.86, .86));
        drawing.DrawEllipse(Gold, null, new Point(0, 26), 5, 8 + 3 * Math.Sin(time * 45));
        Polygon(drawing, Coral, new(-8, 7), new(-16, 21), new(-6, 18), new(6, 18), new(16, 21), new(8, 7));
        drawing.DrawRoundedRectangle(White, Outline, new Rect(-11, -19, 22, 39), 11, 13);
        Polygon(drawing, Coral, new(-9, -15), new(0, -28), new(9, -15));
        Face(drawing, new Point(0, -3), 8, portrait);
        drawing.Pop();
        drawing.Pop();
        drawing.Pop();
    }

    private static Point Curve(Point start, Point control, Point end, double t)
    {
        var a = start + (control - start) * t;
        var b = control + (end - control) * t;
        return a + (b - a) * t;
    }

    private static void DrawAstronaut(DrawingContext drawing, BitmapSource? portrait, int slot)
    {
        var accent = slot switch { 0 => Lavender, 1 => Blue, _ => Coral };
        drawing.DrawRoundedRectangle(accent, Outline, new Rect(-18, -1, 36, 19), 5, 5);
        drawing.DrawEllipse(White, Outline, new Point(-15, 7), 7, 4.5);
        drawing.DrawEllipse(White, Outline, new Point(15, 6), 7, 4.5);
        drawing.DrawEllipse(White, Outline, new Point(-6, 20), 5, 7);
        drawing.DrawEllipse(White, Outline, new Point(6, 20), 5, 7);
        drawing.DrawRoundedRectangle(White, Outline, new Rect(-11, -3, 22, 23), 6, 6);
        drawing.DrawRoundedRectangle(accent, Outline, new Rect(-4, 6, 8, 5), 1, 1);
        drawing.DrawEllipse(White, Outline, new Point(0, -10), 16, 16);
        Face(drawing, new Point(0, -10), 12.5, portrait);
    }

    private static void Face(DrawingContext drawing, Point center, double size, BitmapSource? portrait)
    {
        drawing.DrawEllipse(Blue, Outline, center, size, size);
        drawing.PushClip(new EllipseGeometry(center, size - .8, size - .8));
        if (portrait is not null)
            drawing.DrawImage(portrait, new Rect(center.X - size, center.Y - size, size * 2, size * 2));
        drawing.Pop();
    }

    private static void Polygon(DrawingContext drawing, Brush fill, Point start, params Point[] points)
    {
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(start, true, true);
            path.PolyLineTo(points, true, false);
        }
        drawing.DrawGeometry(fill, Outline, shape);
    }
}
