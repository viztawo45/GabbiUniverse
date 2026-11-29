# Gabbi Universe for Windows

Unzip the portable Windows x64 build, open the **GabbiUniverse** folder, and double-click **GabbiUniverse.exe**. Keep the executable with the files from the ZIP. The portable build includes its .NET runtime and plays offline.

Connect an Xbox controller by USB or pair it in Windows. You can connect it before or during play.

| Xbox controller | What happens | Keyboard |
| --- | --- | --- |
| Left stick | Rotate the world | W, A, S, D |
| A | Visit the next world | Right arrow |
| B | Visit the previous world | Left arrow |
| X | Show a smile, surprised face, sad face, or sleepy face | X |
| Y | Play a short dance | Y |
| LB or RB | Switch between the current world and the solar system | Z |

Gabbi Universe opens on the Sun and wraps around after Makemake. Each visit plays the world's name and a short fact in a female English voice. The background plays a soft ambient loop. Use the speaker button or **M** to mute, and **F11** to enter or leave full screen.

The solar-system view keeps every world on screen at once. Follow the yellow arrow to find your selection, use **A** and **B** to move through the worlds, or click a world directly. The face and dance controls work in both views.

The selected world changes its expression every four seconds. Three astronauts roam the scene and swap faces every ten seconds, working through the full gallery. A rocket arrives every 15–20 seconds, circles the selected world once, and flies away. Both characters use the portraits in `Face gallery/Crops`.

The look changes every five minutes while the app is in the foreground, cycling through Realistic, soft-blue Cozy, and sunny-yellow Chalk. Use the theme button or **T** to preview the next look early.

## Build from source

Use the .NET 8 SDK or newer on Windows. From the repository root:

```powershell
dotnet run --project windows/GabbiUniverse.csproj
dotnet publish windows/GabbiUniverse.csproj -c Release -r win-x64 --self-contained true -o windows/dist/GabbiUniverse
```

The audio files are included. `MakeNarration.ps1` regenerates the spoken facts with a female US English Windows desktop voice. `MakeAmbiance.py` regenerates the background loop using Python 3.

## Credits

- Earth's surface uses NASA Earth Observatory's [Blue Marble Next Generation](https://science.nasa.gov/earth/earth-observatory/blue-marble-next-generation/base-topography/) July 2004 imagery. The other worlds use illustrative surface textures. The display uses adjusted sizes so small worlds are easy to see.
- The spoken facts draw from [NASA's planet and dwarf planet guide](https://science.nasa.gov/solar-system/planets/) and [solar system overview](https://science.nasa.gov/solar-system/solar-system-facts/).
