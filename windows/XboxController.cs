using System.Runtime.InteropServices;

namespace GabbiUniverse;

[Flags]
internal enum PadButtons : ushort
{
    LeftShoulder = 0x0100,
    RightShoulder = 0x0200,
    A = 0x1000,
    B = 0x2000,
    X = 0x4000,
    Y = 0x8000
}

internal sealed class XboxController
{
    private uint? activeSlot;
    private PadButtons held;

    public (bool Connected, PadButtons Pressed, double X, double Y) Poll(bool allowInput)
    {
        if (activeSlot is uint slot && XInputGetState(slot, out var current) == 0)
        {
            var pressed = allowInput ? current.Gamepad.Buttons & ~held : 0;
            held = current.Gamepad.Buttons;
            var (x, y) = allowInput ? Stick(current.Gamepad.LeftX, current.Gamepad.LeftY) : (0d, 0d);
            return (true, pressed, x, y);
        }

        activeSlot = null;
        for (uint candidate = 0; candidate < 4; candidate++)
        {
            if (XInputGetState(candidate, out var found) != 0)
                continue;
            activeSlot = candidate;
            held = found.Gamepad.Buttons;
            return (true, 0, 0, 0);
        }

        held = 0;
        return (false, 0, 0, 0);
    }

    private static (double X, double Y) Stick(short x, short y)
    {
        const double deadZone = 7849;
        const double max = 32767;
        var length = Math.Sqrt((double)x * x + (double)y * y);
        if (length <= deadZone)
            return (0, 0);
        var magnitude = Math.Clamp((length - deadZone) / (max - deadZone), 0, 1);
        return (x / length * magnitude, y / length * magnitude);
    }

    [DllImport("xinput1_4.dll", ExactSpelling = true)]
    private static extern uint XInputGetState(uint userIndex, out State state);

    [StructLayout(LayoutKind.Sequential)]
    private struct State
    {
        public uint Packet;
        public Gamepad Gamepad;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Gamepad
    {
        public PadButtons Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short LeftX;
        public short LeftY;
        public short RightX;
        public short RightY;
    }
}
