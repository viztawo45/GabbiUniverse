using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Media3D;

namespace GabbiUniverse;

internal sealed class PlanetScene
{
    private static readonly MeshGeometry3D Globe = CreateGlobe();
    private static readonly MeshGeometry3D Ring = CreateRing();
    private readonly ModelVisual3D model = new();
    private readonly PerspectiveCamera camera = new(new Point3D(0, 0, 5.6), new Vector3D(0, 0, -1), new Vector3D(0, 1, 0), 40);
    private readonly AxisAngleRotation3D yaw = new(new Vector3D(0, 1, 0), 0);
    private readonly AxisAngleRotation3D pitch = new(new Vector3D(1, 0, 0), 0);
    private readonly AxisAngleRotation3D roll = new(new Vector3D(0, 0, 1), 0);
    private readonly TranslateTransform3D bounce = new();
    private readonly Dictionary<(int, Theme), Material> surfaces = new();

    public PlanetScene(Viewport3D view)
    {
        view.Camera = camera;
        var transforms = new Transform3DGroup();
        transforms.Children.Add(new RotateTransform3D(yaw));
        transforms.Children.Add(new RotateTransform3D(pitch));
        transforms.Children.Add(new RotateTransform3D(roll));
        transforms.Children.Add(bounce);
        model.Transform = transforms;
        view.Children.Add(model);
    }

    public void Show(World world, int index, Theme theme)
    {
        var group = new Model3DGroup();
        var ambient = theme switch
        {
            Theme.Realistic => Color.FromRgb(106, 105, 120),
            Theme.Cozy => Color.FromRgb(160, 143, 159),
            _ => Color.FromRgb(166, 161, 176)
        };
        group.Children.Add(new AmbientLight(ambient));
        group.Children.Add(new DirectionalLight(Color.FromRgb(238, 225, 214), new Vector3D(0.86, -0.65, -0.97)));
        group.Children.Add(new DirectionalLight(Color.FromRgb(79, 88, 129), new Vector3D(-1, -0.1, 0.45)));

        if (!surfaces.TryGetValue((index, theme), out var material))
        {
            var brush = new ImageBrush(PlanetTexture.Paint(world, theme, index)) { Stretch = Stretch.Fill };
            var paint = new MaterialGroup();
            paint.Children.Add(new DiffuseMaterial(brush));
            if (world.Surface == Surface.Sun)
                paint.Children.Add(new EmissiveMaterial(new SolidColorBrush(Color.FromArgb(44, 255, 126, 31))));
            paint.Freeze();
            surfaces[(index, theme)] = material = paint;
        }
        var globe = new GeometryModel3D(Globe, material)
        {
            Transform = new ScaleTransform3D(world.Size * (world.Shape < 1 ? 1.24 : 1), world.Size * world.Shape, world.Size)
        };
        group.Children.Add(globe);

        if (world.Rings != 0)
        {
            var bands = new LinearGradientBrush { StartPoint = new Point(0, 0), EndPoint = new Point(1, 0) };
            var ringColor = theme == Theme.Cozy ? Color.FromRgb(255, 196, 207) : world.Tint(2);
            var stops = world.Rings == 1
                ? new (double, byte)[] { (0, 0), (.06, 105), (.18, 192), (.3, 225), (.44, 195), (.46, 38), (.51, 62), (.55, 189), (.64, 214), (.75, 150), (.84, 187), (.94, 143), (1, 0) }
                : new (double, byte)[] { (0, 0), (.16, 17), (.21, 125), (.24, 34), (.54, 14), (.59, 150), (.62, 35), (.83, 10), (.87, 91), (.91, 16), (1, 0) };
            foreach (var (offset, alpha) in stops)
                bands.GradientStops.Add(new GradientStop(Color.FromArgb(alpha, ringColor.R, ringColor.G, ringColor.B), offset));
            var ringMaterial = new DiffuseMaterial(bands);
            var ringTransforms = new Transform3DGroup();
            ringTransforms.Children.Add(new ScaleTransform3D(world.Size, world.Size, world.Size));
            ringTransforms.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(1, 0, 0), world.Rings == 1 ? 25 : 19)));
            ringTransforms.Children.Add(new RotateTransform3D(new AxisAngleRotation3D(new Vector3D(0, 0, 1), world.Name == "Uranus" ? 73 : -16)));
            group.Children.Add(new GeometryModel3D(Ring, ringMaterial) { BackMaterial = ringMaterial, Transform = ringTransforms });
        }
        model.Content = group;
    }

    public double Fit(double width, double height)
    {
        // WPF measures camera field of view across the viewport width.
        camera.FieldOfView = Math.Clamp(2 * Math.Atan(width / Math.Max(1, height) * .35) * 180 / Math.PI, 20, 140);
        return width / (2 * Math.Tan(camera.FieldOfView * Math.PI / 360) * camera.Position.Z);
    }

    public void Pose(double heading, double tilt, double sway, double lift)
    {
        yaw.Angle = heading;
        pitch.Angle = tilt;
        roll.Angle = sway;
        bounce.OffsetY = lift;
    }

    private static MeshGeometry3D CreateGlobe()
    {
        const int rows = 48, columns = 96;
        var mesh = new MeshGeometry3D();
        for (var row = 0; row <= rows; row++)
        for (var column = 0; column <= columns; column++)
        {
            var u = (double)column / columns;
            var v = (double)row / rows;
            var longitude = (u - .5) * Math.Tau;
            var colatitude = v * Math.PI;
            var normal = new Vector3D(Math.Sin(colatitude) * Math.Sin(longitude), Math.Cos(colatitude),
                Math.Sin(colatitude) * Math.Cos(longitude));
            mesh.Positions.Add((Point3D)normal);
            mesh.Normals.Add(normal);
            mesh.TextureCoordinates.Add(new Point(u, v));
        }
        for (var row = 0; row < rows; row++)
        for (var column = 0; column < columns; column++)
        {
            var a = row * (columns + 1) + column;
            var b = a + columns + 1;
            mesh.TriangleIndices.Add(a);
            mesh.TriangleIndices.Add(b);
            mesh.TriangleIndices.Add(a + 1);
            mesh.TriangleIndices.Add(a + 1);
            mesh.TriangleIndices.Add(b);
            mesh.TriangleIndices.Add(b + 1);
        }
        mesh.Freeze();
        return mesh;
    }

    private static MeshGeometry3D CreateRing()
    {
        const int sides = 120;
        var mesh = new MeshGeometry3D();
        for (var index = 0; index <= sides; index++)
        {
            var angle = index * Math.Tau / sides;
            for (var edge = 0; edge < 2; edge++)
            {
                var radius = edge == 0 ? 1.22 : 1.94;
                mesh.Positions.Add(new Point3D(Math.Cos(angle) * radius, 0, Math.Sin(angle) * radius));
                mesh.Normals.Add(new Vector3D(0, 1, 0));
                mesh.TextureCoordinates.Add(new Point(edge, 0.5));
            }
            if (index == sides)
                continue;
            var a = index * 2;
            foreach (var vertex in new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 })
                mesh.TriangleIndices.Add(vertex);
        }
        mesh.Freeze();
        return mesh;
    }
}


