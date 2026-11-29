using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace GabbiUniverse;

internal static class PlanetTexture
{
    private const int Width = 640;
    private const int Height = 320;
    private static readonly Lazy<BitmapSource?> EarthMap = new(LoadEarthMap);

    public static BitmapSource Paint(World world, Theme theme, int seed)
    {
        byte[]? earthPixels = null;
        if (world.Surface == Surface.Earth && EarthMap.Value is { } map)
        {
            var resized = new TransformedBitmap(map, new ScaleTransform((double)Width / map.PixelWidth, (double)Height / map.PixelHeight));
            var formatted = new FormatConvertedBitmap(resized, PixelFormats.Bgra32, null, 0);
            earthPixels = new byte[Width * Height * 4];
            formatted.CopyPixels(earthPixels, Width * 4, 0);
        }

        var palette = Enumerable.Range(0, 3).Select(world.Tint).ToArray();
        var pixels = new byte[Width * Height * 4];
        var random = new Random(seed * 29 + 7);
        var craters = Enumerable.Range(0, 30).Select(_ =>
        {
            var longitude = random.NextDouble() * Math.Tau;
            var y = random.NextDouble() * 2 - 1;
            var radius = Math.Sqrt(1 - y * y);
            return (X: Math.Cos(longitude) * radius, Y: y, Z: Math.Sin(longitude) * radius,
                Size: .025 + random.NextDouble() * random.NextDouble() * .16);
        }).ToArray();

        for (var row = 0; row < Height; row++)
        {
            var v = (double)row / Height;
            var latitude = (.5 - v) * Math.PI;
            var y = Math.Sin(latitude);
            var radius = Math.Cos(latitude);
            for (var col = 0; col < Width; col++)
            {
                var u = (double)col / Width;
                var longitude = (u - .5) * Math.Tau;
                var x = Math.Sin(longitude) * radius;
                var z = Math.Cos(longitude) * radius;
                var coarse = Noise(x * 4 + seed, y * 4, z * 4);
                var medium = Noise(x * 12, y * 12 + seed, z * 12);
                var fine = Noise(x * 33, y * 33, z * 33 + seed);
                var grain = Hash(col, row, seed);
                var offset = (row * Width + col) * 4;
                var tone = .56 + .37 * coarse + .24 * medium + .12 * fine;
                var color = Shade(palette, tone);

                switch (world.Surface)
                {
                    case Surface.Sun:
                        var cells = .47 + coarse * .22 + medium * .34 + Math.Abs(fine) * .26 + grain * .08;
                        color = Shade(palette, cells);
                        break;
                    case Surface.Rock:
                    case Surface.Pluto:
                        foreach (var crater in craters)
                        {
                            var depth = 2 - 2 * (crater.X * x + crater.Y * y + crater.Z * z);
                            if (depth >= crater.Size * crater.Size)
                                continue;
                            var d = Math.Sqrt(Math.Max(0, depth)) / crater.Size;
                            tone += d > .79 ? .16 * Math.Sin((1 - d) * 15) : -.18 * (1 - d);
                        }
                        color = Shade(palette, tone);
                        if (world.Surface == Surface.Pluto && Heart((u - .56) * 13, (v - .55) * 8))
                            color = Blend(color, palette[2], .67 + medium * .2);
                        if (world.Name == "Ceres" && Math.Pow((u - .54) * 100, 2) + Math.Pow((v - .44) * 72, 2) < 1)
                            color = Blend(color, Colors.White, .63);
                        break;
                    case Surface.Bands:
                    case Surface.Jupiter:
                        var bend = coarse * .028 + medium * .009;
                        var wave = Math.Sin((v + bend) * 40) * .17 + Math.Sin((v + bend) * 93) * .11;
                        color = Shade(palette, .59 + wave + medium * .13 + fine * .10);
                        if (world.Surface == Surface.Jupiter)
                        {
                            var storm = Math.Sqrt(Math.Pow((u - .55) * 23, 2) + Math.Pow((v - .61) * 32, 2));
                            if (storm < 1.15)
                                color = Blend(color, Color.FromRgb(176, 84, 55), (1 - Math.Min(1, storm / 1.15)) * .7 + .18 * Math.Sin(storm * 18) + .14);
                        }
                        break;
                    case Surface.Earth:
                        if (earthPixels != null)
                        {
                            color = Color.FromRgb(earthPixels[offset + 2], earthPixels[offset + 1], earthPixels[offset]);
                            var ocean = color.B > color.R * 1.19 && color.B > color.G * 1.13;
                            color = theme switch
                            {
                                Theme.Cozy => Blend(color, ocean ? Color.FromRgb(111, 185, 239) : Color.FromRgb(136, 212, 149), .60),
                                Theme.Realistic when ocean => Blend(color, Color.FromRgb(29, 88, 165), .57 + coarse * .07),
                                Theme.Chalk when ocean => Blend(color, Color.FromRgb(83, 139, 192), .55),
                                _ => color
                            };
                        }
                        else
                        {
                            var land = coarse + medium * .28;
                            color = land > .16
                                ? Blend(Color.FromRgb(54, 111, 60), Color.FromRgb(179, 167, 104), land)
                                : Blend(palette[0], palette[1], .65 + coarse * .45);
                            if (Math.Abs(y) + medium * .08 > .91)
                                color = Blend(color, Color.FromRgb(230, 242, 247), .9);
                        }
                        var cloudCover = Math.Clamp((coarse + medium * .61 + fine * .2 - .35) * 3, 0, .51);
                        color = Blend(color, Color.FromRgb(226, 241, 251), cloudCover);
                        break;
                }

                if (theme == Theme.Cozy)
                {
                    color = Blend(color, Color.FromRgb(255, 214, 220), .29 + coarse * .045);
                    if (grain > .965)
                        color = Blend(color, Colors.White, .26);
                }
                if (theme == Theme.Chalk)
                {
                    var hatch = Math.Sin((col + row * 1.7) * .8 + medium * 3) * .07;
                    var rubbed = Math.Clamp(.28 + grain * .22 + fine * .24 + hatch, 0, .68);
                    color = Blend(color, Color.FromRgb(246, 234, 211), .45);
                    color = Blend(color, Color.FromRgb(32, 31, 49), rubbed);
                    if (grain > .87)
                        color = Blend(color, Color.FromRgb(255, 247, 222), .38);
                }
                pixels[offset] = color.B;
                pixels[offset + 1] = color.G;
                pixels[offset + 2] = color.R;
                pixels[offset + 3] = 255;
            }
        }
        var bitmap = BitmapSource.Create(Width, Height, 96, 96, PixelFormats.Bgra32, null, pixels, Width * 4);
        bitmap.Freeze();
        return bitmap;
    }

    private static BitmapSource? LoadEarthMap()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Assets", "earth-map.jpg");
        if (!File.Exists(path))
            return null;
        using var stream = File.OpenRead(path);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.StreamSource = stream;
        bitmap.DecodePixelWidth = 1600;
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.EndInit();
        bitmap.Freeze();
        return bitmap;
    }

    private static bool Heart(double x, double y)
    {
        var a = x * x + y * y - .38;
        return a * a * a + x * x * y * y * y < 0;
    }

    private static Color Shade(Color[] colors, double tone) => tone < .52
        ? Blend(colors[0], colors[1], tone / .52)
        : Blend(colors[1], colors[2], (tone - .52) / .48);

    internal static Color Blend(Color from, Color to, double amount)
    {
        amount = Math.Clamp(amount, 0, 1);
        return Color.FromRgb((byte)(from.R + (to.R - from.R) * amount),
            (byte)(from.G + (to.G - from.G) * amount), (byte)(from.B + (to.B - from.B) * amount));
    }

    private static double Noise(double x, double y, double z)
    {
        var ix = (int)Math.Floor(x);
        var iy = (int)Math.Floor(y);
        var iz = (int)Math.Floor(z);
        var sx = Smooth(x - ix);
        var sy = Smooth(y - iy);
        var sz = Smooth(z - iz);
        var near = Lerp(Lerp(Hash(ix, iy, iz), Hash(ix + 1, iy, iz), sx),
            Lerp(Hash(ix, iy + 1, iz), Hash(ix + 1, iy + 1, iz), sx), sy);
        var far = Lerp(Lerp(Hash(ix, iy, iz + 1), Hash(ix + 1, iy, iz + 1), sx),
            Lerp(Hash(ix, iy + 1, iz + 1), Hash(ix + 1, iy + 1, iz + 1), sx), sy);
        return Lerp(near, far, sz);
    }

    private static double Lerp(double from, double to, double t) => from + (to - from) * t;
    private static double Smooth(double t) => t * t * (3 - 2 * t);

    private static double Hash(int x, int y, int z)
    {
        var bits = unchecked((uint)(x * 374761393 + y * 668265263 + z * 1446648779));
        bits = (bits ^ (bits >> 13)) * 1274126177u;
        return ((bits ^ (bits >> 16)) & 0xffff) / 32767.5 - 1;
    }
}
