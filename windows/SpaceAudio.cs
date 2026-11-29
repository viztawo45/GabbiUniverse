using System.IO;
using System.Windows.Media;

namespace GabbiUniverse;

internal sealed class SpaceAudio : IDisposable
{
    private readonly MediaPlayer ambiance = new();
    private readonly MediaPlayer voice = new();
    private bool muted;
    private bool speaking;

    public SpaceAudio()
    {
        ambiance.MediaEnded += (_, _) =>
        {
            ambiance.Position = TimeSpan.Zero;
            ambiance.Play();
        };
        voice.MediaEnded += (_, _) => FinishSpeaking();
        voice.MediaFailed += (_, _) => FinishSpeaking();
        UpdateVolume();
    }

    public void Start()
    {
        ambiance.Open(Asset("ambiance.wav"));
        ambiance.Play();
    }

    public void Narrate(World world)
    {
        voice.Close();
        if (muted)
            return;
        speaking = true;
        UpdateVolume();
        voice.Open(Asset(world.Name.ToLowerInvariant() + ".wav"));
        voice.Play();
    }

    public bool ToggleMute()
    {
        muted = !muted;
        if (muted)
        {
            voice.Close();
            speaking = false;
        }
        UpdateVolume();
        return muted;
    }

    private void FinishSpeaking()
    {
        speaking = false;
        UpdateVolume();
    }

    private void UpdateVolume()
    {
        ambiance.Volume = muted ? 0 : speaking ? .20 : .38;
        voice.Volume = muted ? 0 : .75;
    }

    private static Uri Asset(string fileName) => new(Path.Combine(AppContext.BaseDirectory, "Assets", fileName));

    public void Dispose()
    {
        voice.Close();
        ambiance.Close();
    }
}
