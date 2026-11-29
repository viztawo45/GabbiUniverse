using System.Windows;
using System.Windows.Media;

namespace GabbiUniverse;

internal enum Expression { Smile, Surprise, Sad, Sleepy }

public sealed class PlayOverlay : FrameworkElement
{
    private double radius;
    private double heightFactor;
    private double sway;
    private double lift;
    private double dance;
    private Expression expression;
    private Theme theme;

    private static readonly Brush Ink = Starfield.Brush(Color.FromRgb(39, 30, 51));
    private static readonly Brush Cream = Starfield.Brush(Color.FromRgb(255, 246, 225));
    private static readonly Brush Blush = Starfield.Brush(Color.FromArgb(160, 245, 130, 152));
    private static readonly Brush Spark = Starfield.Brush(Color.FromRgb(250, 213, 150));
    private static readonly Brush Lilac = Starfield.Brush(Color.FromRgb(208, 182, 255));

    internal void Pose(double bodyRadius, double shape, Expression face, Theme style, double roll, double rise, double danceTime)
    {
        if (radius == bodyRadius && heightFactor == shape && expression == face && theme == style && sway == roll &&
            lift == rise && dance == danceTime)
            return;
        (radius, heightFactor, expression, theme, sway, lift, dance) = (bodyRadius, shape, face, style, roll, rise, danceTime);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext drawing)
    {
        var center = new Point(ActualWidth / 2, ActualHeight / 2 - lift);
        if (theme == Theme.Chalk && radius > 1)
        {
            var brush = Starfield.Brush(Color.FromArgb(94, 222, 224, 197));
            var perimeter = new Pen(brush, 1.7) { DashStyle = new DashStyle([7, 2, 2, 2, 10, 3], 1) };
            drawing.DrawEllipse(null, perimeter, center, radius * (heightFactor < 1 ? 1.26 : 1.02), radius * heightFactor * 1.02);
        }
        if (dance > 0)
            DrawDance(drawing, center, radius, dance);

        DrawFace(drawing, center, radius * Math.Max(.75, heightFactor), expression, theme, sway);
    }

    internal static void DrawFace(DrawingContext drawing, Point center, double faceRadius, Expression expression, Theme theme, double sway)
    {
        if (faceRadius < 1)
            return;
        drawing.PushTransform(new TranslateTransform(center.X, center.Y));
        drawing.PushTransform(new RotateTransform(-sway));
        drawing.PushTransform(new ScaleTransform(faceRadius, faceRadius));
        var pen = new Pen(Ink, .036)
        {
            StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round
        };
        var eye = Ink;
        foreach (var x in new[] { -.25, .25 })
        {
            if (expression == Expression.Sleepy)
                Curve(drawing, pen, new Point(x - .06, -.055), new Point(x, .025), new Point(x + .06, -.055));
            else
            {
                drawing.DrawEllipse(eye, null, new Point(x, -.075), .064, expression == Expression.Surprise ? .086 : .091);
                if (theme != Theme.Chalk)
                    drawing.DrawEllipse(Cream, null, new Point(x - .018, -.105), .020, .023);
                if (expression == Expression.Sad)
                    Curve(drawing, pen, new Point(x - .065, -.21), new Point(x, -.22), new Point(x + .05, -.25));
            }
            drawing.DrawEllipse(Blush, null, new Point(x * 1.45, .10), .076, .041);
        }

        switch (expression)
        {
            case Expression.Smile:
                Curve(drawing, pen, new Point(-.11, .09), new Point(0, .255), new Point(.11, .09));
                break;
            case Expression.Surprise:
                drawing.DrawEllipse(eye, null, new Point(0, .16), .071, .086);
                break;
            case Expression.Sad:
                Curve(drawing, pen, new Point(-.093, .20), new Point(0, .048), new Point(.093, .20));
                drawing.DrawEllipse(Starfield.Brush(Color.FromRgb(165, 220, 251)), null, new Point(.261, .065), .024, .052);
                break;
            case Expression.Sleepy:
                drawing.DrawEllipse(null, pen, new Point(0, .139), .044, .030);
                break;
        }
        drawing.Pop();
        drawing.Pop();
        drawing.Pop();
    }

    internal static void DrawDance(DrawingContext drawing, Point center, double radius, double dance)
    {
        drawing.PushOpacity(Math.Clamp(Math.Min(dance * 5, (2.6 - dance) * 4), 0, 1));
        var spread = Math.Clamp(radius * .25, 6, 25);
        for (var i = 0; i < 8; i++)
        {
            var angle = i * Math.Tau / 8 + dance * .8;
            var point = new Point(center.X + Math.Cos(angle) * (radius + spread * (1 + i % 2 * .4)),
                center.Y + Math.Sin(angle) * (radius + spread * .8));
            Starfield.Sparkle(drawing, point, Math.Clamp(radius * .12, 2, 4.5) + (i % 3) * .4, i % 2 == 0 ? Spark : Lilac);
        }
        drawing.Pop();
    }

    private static void Curve(DrawingContext drawing, Pen pen, Point start, Point control, Point end)
    {
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(start, false, false);
            path.QuadraticBezierTo(control, end, true, false);
        }
        drawing.DrawGeometry(null, pen, shape);
    }
}
