using System.IO;
using System.Text.Json;
using System.Windows.Media;

namespace GabbiUniverse;

internal enum Theme { Realistic, Cozy, Chalk }
internal enum Surface { Sun, Rock, Bands, Earth, Jupiter, Pluto }

internal sealed record World(string Name, string Kind, string Fact, string[] Colors, Surface Surface,
    double Size, int Rings = 0, double Shape = 1)
{
    public Color Tint(int index) => (Color)ColorConverter.ConvertFromString(Colors[index]);

    public static World[] Load()
    {
        using var stream = File.OpenRead(Path.Combine(AppContext.BaseDirectory, "Assets", "worlds.json"));
        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter());
        return JsonSerializer.Deserialize<World[]>(stream, options)!;
    }
}
