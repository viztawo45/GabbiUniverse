using System.Globalization;
using System.Windows;
using System.Windows.Media;

namespace GabbiUniverse;

public sealed class SolarSystemView : FrameworkElement
{
    private static readonly Brush Ink = Starfield.Brush(Color.FromRgb(28, 34, 65));
    private static readonly Brush Arrow = Starfield.Brush(Color.FromRgb(255, 187, 66));
    private static readonly Brush Cream = Starfield.Brush(Color.FromRgb(255, 249, 220));
    private static readonly Typeface Labels = new("Segoe UI");
    private World[] worlds = [];
    private FormattedText[] names = [];
    private Brush[] paints = [];
    private int selection;
    private Theme theme;
    private Expression face;
    private double roll;
    private double rise;
    private double dance;

    internal void SetWorlds(World[] catalogue)
    {
        worlds = catalogue;
        paints = worlds.Select(world =>
        {
            var gradient = new RadialGradientBrush(world.Tint(2), world.Tint(0))
            {
                GradientOrigin = new Point(.31, .21),
                GradientStops = { new GradientStop(world.Tint(1), .58) }
            };
            gradient.Freeze();
            return (Brush)gradient;
        }).ToArray();
    }

    internal void Pose(int selected, Theme style, Expression expression, double sway, double lift, double danceTime)
    {
        (selection, theme, face, roll, rise, dance) = (selected, style, expression, sway, lift, danceTime);
        InvalidateVisual();
    }

    internal (Point Center, double Radius) Marker(int index)
    {
        var columns = ActualWidth >= 590 ? 7 : 5;
        var rows = Math.Max(1, (worlds.Length + columns - 1) / columns);
        var row = index / columns;
        var column = index % columns;
        var count = Math.Min(columns, worlds.Length - row * columns);
        if (row % 2 == 1)
            column = count - 1 - column;
        var margin = 62d;
        var width = Math.Max(1, ActualWidth - margin * 2);
        var cell = width / columns;
        var rowHeight = Math.Min(105, ActualHeight / rows);
        var center = new Point(ActualWidth / 2 + (column - (count - 1) / 2d) * cell,
            ActualHeight / 2 + (row - (rows - 1) / 2d) * rowHeight + (column % 2 - .5) * 7);
        var radius = Math.Min(Math.Min(cell * .31, rowHeight * .26), 30) * worlds[index].Size;
        return (center, radius);
    }

    internal int HitWorld(Point point)
    {
        var hit = -1;
        var closest = double.PositiveInfinity;
        for (var i = 0; i < worlds.Length; i++)
        {
            var (center, radius) = Marker(i);
            var distance = (point - center).Length;
            if (distance <= radius + 10 && distance < closest)
            {
                hit = i;
                closest = distance;
            }
        }
        return hit;
    }

    protected override void OnRender(DrawingContext drawing)
    {
        if (worlds.Length == 0 || ActualWidth <= 0 || ActualHeight <= 0)
            return;

        var pixelsPerDip = VisualTreeHelper.GetDpi(this).PixelsPerDip;
        if (names.Length != worlds.Length || names[0].PixelsPerDip != pixelsPerDip)
            names = worlds.Select(world => new FormattedText(world.Name, CultureInfo.CurrentUICulture,
                FlowDirection.LeftToRight, Labels, 10, Cream, pixelsPerDip)).ToArray();

        var route = new Pen(Starfield.Brush(theme == Theme.Realistic
            ? Color.FromArgb(135, 165, 184, 255) : Color.FromArgb(135, 55, 64, 102)), 1.4)
        { DashStyle = DashStyles.Dot };
        for (var i = 1; i < worlds.Length; i++)
            drawing.DrawLine(route, Marker(i - 1).Center, Marker(i).Center);

        for (var i = 0; i < worlds.Length; i++)
        {
            var (center, radius) = Marker(i);
            var world = worlds[i];
            var selected = i == selection;
            if (selected)
            {
                center.Y -= rise * radius;
                if (dance > 0)
                    PlayOverlay.DrawDance(drawing, center, radius, dance);
            }

            drawing.PushTransform(new RotateTransform(selected ? -roll : 0, center.X, center.Y));
            if (world.Rings != 0)
            {
                drawing.PushTransform(new RotateTransform(i == 7 ? -65 : -20, center.X, center.Y));
                drawing.DrawEllipse(null, new Pen(Starfield.Brush(world.Tint(2)), 2.5), center, radius * 1.38, radius * .43);
                drawing.Pop();
            }
            var rim = new Pen(selected ? Cream : Ink, selected ? 1.6 : 1);
            drawing.DrawEllipse(paints[i], rim, center, radius, radius * world.Shape);
            drawing.Pop();

            if (selected)
            {
                PlayOverlay.DrawFace(drawing, center, radius, face, theme, roll);
                DrawArrow(drawing, new Point(center.X, center.Y - radius - 5));
            }

            var name = names[i];
            var label = new Point(center.X - name.Width / 2, center.Y + radius + 4);
            drawing.DrawRoundedRectangle(Ink, null, new Rect(label.X - 4, label.Y - 1, name.Width + 8, name.Height + 2), 5, 5);
            drawing.DrawText(name, label);
        }
    }

    private static void DrawArrow(DrawingContext drawing, Point tip)
    {
        var shape = new StreamGeometry();
        using (var path = shape.Open())
        {
            path.BeginFigure(tip, true, true);
            path.LineTo(tip + new Vector(-8, -9), true, false);
            path.LineTo(tip + new Vector(-3, -9), true, false);
            path.LineTo(tip + new Vector(-3, -15), true, false);
            path.LineTo(tip + new Vector(3, -15), true, false);
            path.LineTo(tip + new Vector(3, -9), true, false);
            path.LineTo(tip + new Vector(8, -9), true, false);
        }
        drawing.DrawGeometry(Arrow, new Pen(Ink, 1.5) { LineJoin = PenLineJoin.Round }, shape);
    }
}
