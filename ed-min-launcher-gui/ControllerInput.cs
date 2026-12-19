using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace ed_min_launcher_gui;

/// <summary>
/// One connected controller at one moment (v0.12.1), in the game's terms: <paramref name="Id"/> is the device as
/// <c>.binds</c> files write it (8 hex digits, vendor then product) or <c>XInput&lt;n&gt;</c> for an Xbox-style pad;
/// <paramref name="Pressed"/> the keys held (<c>Joy_3</c>, <c>Joy_POV1Up</c>, <c>GamePad_FaceDown</c>);
/// <paramref name="Axes"/> each axis key (<c>Joy_XAxis</c>, <c>GamePad_LStickX</c>) with its position from 0 to 1;
/// <paramref name="Slot"/> where it was read (the WinMM joystick number), which tells two identical devices apart.
/// </summary>
internal sealed record ControllerState(string Id, IReadOnlySet<string> Pressed, IReadOnlyDictionary<string, double> Axes, int Slot = 0)
{
    /// <summary>What the watcher keys a device by: its id and slot.</summary>
    internal string Key => Id + "#" + Slot;

    /// <summary>An Xbox-style pad read through XInput: its keys are <c>GamePad_</c> keys, whatever device a file names.</summary>
    public bool IsPad => Id.StartsWith(ControllerStates.PadPrefix, StringComparison.Ordinal);
}

/// <summary>
/// An input the device test saw (v0.12.1): the device, the key (<c>Joy_10</c>, <c>Joy_XAxis</c>) and, for an axis, the
/// half that moved (<c>Pos_Joy_XAxis</c>), which buttons-on-an-axis bindings use.
/// </summary>
internal sealed record ControllerInput(string Device, string Key, string? HalfKey = null)
{
    /// <summary>"VKB-Sim Gladiator EVO R: Button 10", "Gamepad: A", "Right stick: X axis +".</summary>
    public string Describe(DeviceNames devices)
    {
        var input = new InputKey(Device, HalfKey ?? Key);
        return devices.Describe(input) + ": " + devices.KeyName(input);
    }
}

/// <summary>
/// Keyboard keys and mouse buttons in the game's terms (v0.12.1, "Filter by button"): <c>Key_A</c>, <c>Key_LeftShift</c>,
/// <c>Mouse_1</c>, the wheel as <c>Mouse_ZAxis</c>. Pure, so it's tested.
/// </summary>
internal static class KeyboardMouse
{
    private static readonly Dictionary<Keys, string> Named = new()
    {
        [Keys.Space] = "Space",
        [Keys.Enter] = "Enter",
        [Keys.Tab] = "Tab",
        [Keys.Back] = "Backspace",
        [Keys.Insert] = "Insert",
        [Keys.Delete] = "Delete",
        [Keys.Home] = "Home",
        [Keys.End] = "End",
        [Keys.PageUp] = "PageUp",
        [Keys.PageDown] = "PageDown",
        [Keys.Up] = "UpArrow",
        [Keys.Down] = "DownArrow",
        [Keys.Left] = "LeftArrow",
        [Keys.Right] = "RightArrow",
        [Keys.CapsLock] = "CapsLock",
        [Keys.OemMinus] = "Minus",
        [Keys.Oemplus] = "Equals",
        [Keys.OemOpenBrackets] = "LeftBracket",
        [Keys.OemCloseBrackets] = "RightBracket",
        [Keys.OemSemicolon] = "SemiColon",
        [Keys.OemQuotes] = "Apostrophe",
        [Keys.OemBackslash] = "BackSlash",
        [Keys.OemPipe] = "BackSlash",
        [Keys.Oemcomma] = "Comma",
        [Keys.OemPeriod] = "Period",
        [Keys.OemQuestion] = "Slash",
        [Keys.Oemtilde] = "Grave",
        [Keys.Add] = "Numpad_Add",
        [Keys.Subtract] = "Numpad_Subtract",
        [Keys.Multiply] = "Numpad_Multiply",
        [Keys.Divide] = "Numpad_Divide",
        [Keys.Decimal] = "Numpad_Decimal",
    };

    /// <summary>
    /// The game's name for a key (<paramref name="key"/> without modifier flags), or null for one it has no name for.
    /// <paramref name="right"/> says the right-hand Shift, Ctrl or Alt is down (Windows reports both as one key).
    /// </summary>
    public static string? Key(Keys key, bool right)
    {
        string? name = key switch
        {
            >= Keys.A and <= Keys.Z => key.ToString(),
            >= Keys.D0 and <= Keys.D9 => ((int)(key - Keys.D0)).ToString(System.Globalization.CultureInfo.InvariantCulture),
            >= Keys.NumPad0 and <= Keys.NumPad9 => "Numpad_" + (int)(key - Keys.NumPad0),
            >= Keys.F1 and <= Keys.F24 => key.ToString(),
            Keys.ShiftKey or Keys.LShiftKey or Keys.RShiftKey => (right || key == Keys.RShiftKey ? "Right" : "Left") + "Shift",
            Keys.ControlKey or Keys.LControlKey or Keys.RControlKey => (right || key == Keys.RControlKey ? "Right" : "Left") + "Control",
            Keys.Menu or Keys.LMenu or Keys.RMenu => (right || key == Keys.RMenu ? "Right" : "Left") + "Alt",
            _ => Named.GetValueOrDefault(key),
        };
        return name == null ? null : "Key_" + name;
    }

    /// <summary>A mouse button as the game names it (<c>Mouse_1</c> left, 2 right, 3 middle, 4 and 5 the side buttons), or null.</summary>
    public static string? MouseButton(MouseButtons button) => button switch
    {
        MouseButtons.Left => "Mouse_1",
        MouseButtons.Right => "Mouse_2",
        MouseButtons.Middle => "Mouse_3",
        MouseButtons.XButton1 => "Mouse_4",
        MouseButtons.XButton2 => "Mouse_5",
        _ => null,
    };

    /// <summary>The wheel turned up (positive <paramref name="delta"/>) or down.</summary>
    public static ControllerInput Wheel(int delta) => new("Mouse", "Mouse_ZAxis", delta > 0 ? "Pos_Mouse_ZAxis" : "Neg_Mouse_ZAxis");
}

/// <summary>Reads the connected controllers (v0.12.1). The real one is <see cref="WinMmXInputSource"/>; tests pass their own.</summary>
internal interface IControllerSource
{
    /// <summary>Every connected controller now. Never throws; none when nothing can be read.</summary>
    IReadOnlyList<ControllerState> Poll();
}

/// <summary>
/// Turns controller snapshots into the inputs that just became active (v0.12.1, the device test): a key pressed, or an
/// axis moved far from where it was when the test started. Pure: no devices, no clock.
/// </summary>
internal sealed class InputWatcher
{
    /// <summary>How far an axis must move from its start to count: 0.35 of its range (70% of a stick's push from centre, a throttle past its middle).</summary>
    public const double AxisMove = 0.35;

    /// <summary>How close to its start an axis must come back before it can count again.</summary>
    public const double AxisRearm = 0.15;

    private readonly Dictionary<string, ControllerState> baseline = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, ControllerState> previous = new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<(string Device, string Axis)> moved = [];

    /// <summary>
    /// The inputs that became active since the last snapshot, in device order. A device's first snapshot only sets its
    /// start (an axis that's already pushed, or a button already held, doesn't count). A device missing from a snapshot
    /// is forgotten, so when it comes back it starts afresh. Devices are told apart by id and slot.
    /// </summary>
    public IReadOnlyList<ControllerInput> Next(IReadOnlyList<ControllerState> current)
    {
        var present = new HashSet<string>(current.Select(s => s.Key), StringComparer.OrdinalIgnoreCase);
        foreach (string gone in this.previous.Keys.Where(k => !present.Contains(k)).ToList())
        {
            this.previous.Remove(gone);
            this.baseline.Remove(gone);
            this.moved.RemoveWhere(m => string.Equals(m.Device, gone, StringComparison.OrdinalIgnoreCase));
        }

        var inputs = new List<ControllerInput>();
        foreach (ControllerState state in current)
        {
            string key = state.Key;
            if (!this.previous.TryGetValue(key, out ControllerState? before))
            {
                this.baseline[key] = state;
                this.previous[key] = state;
                continue;
            }

            inputs.AddRange(state.Pressed.Where(k => !before.Pressed.Contains(k)).Order(StringComparer.Ordinal).Select(k => new ControllerInput(state.Id, k)));

            ControllerState start = this.baseline[key];
            foreach ((string axis, double value) in state.Axes.OrderBy(a => a.Key, StringComparer.Ordinal))
            {
                if (!start.Axes.TryGetValue(axis, out double origin))
                {
                    continue;
                }

                double distance = value - origin;
                bool wasMoved = this.moved.Contains((key, axis));
                if (!wasMoved && Math.Abs(distance) > AxisMove)
                {
                    this.moved.Add((key, axis));
                    inputs.Add(new ControllerInput(state.Id, axis, (distance > 0 ? "Pos_" : "Neg_") + axis));
                }
                else if (wasMoved && Math.Abs(distance) < AxisRearm)
                {
                    this.moved.Remove((key, axis));
                }
            }

            this.previous[key] = state;
        }

        return inputs;
    }
}

/// <summary>How raw WinMM and XInput readings become <see cref="ControllerState"/>s (v0.12.1). Pure, so it's tested.</summary>
internal static class ControllerStates
{
    public const string PadPrefix = "XInput";

    private static readonly (ushort Bit, string Key)[] PadButtons =
    [
        (0x0001, "GamePad_DPadUp"), (0x0002, "GamePad_DPadDown"), (0x0004, "GamePad_DPadLeft"), (0x0008, "GamePad_DPadRight"),
        (0x0010, "GamePad_Start"), (0x0020, "GamePad_Back"), (0x0040, "GamePad_LThumb"), (0x0080, "GamePad_RThumb"),
        (0x0100, "GamePad_LBumper"), (0x0200, "GamePad_RBumper"),
        (0x1000, "GamePad_FaceDown"), (0x2000, "GamePad_FaceRight"), (0x4000, "GamePad_FaceLeft"), (0x8000, "GamePad_FaceUp"),
    ];

    /// <summary>The id a <c>.binds</c> file uses for a USB vendor and product: <c>231D0200</c>.</summary>
    public static string Id(int vendor, int product) => $"{vendor & 0xFFFF:X4}{product & 0xFFFF:X4}";

    /// <summary>
    /// A WinMM joystick: button bit n-1 is <c>Joy_n</c> (up to 32); the hat (<paramref name="pov"/> in hundredths of a
    /// degree, outside 0-35999 when centred) is <c>Joy_POV1Up/Right/Down/Left</c>, a diagonal both; each axis in
    /// <paramref name="axes"/> (key without <c>Joy_</c>, raw value and range) scaled to 0-1.
    /// </summary>
    public static ControllerState Joystick(string id, uint buttons, int pov, IEnumerable<(string Axis, uint Value, uint Min, uint Max)> axes, int slot = 0)
    {
        var pressed = new HashSet<string>(StringComparer.Ordinal);
        for (int bit = 0; bit < 32; bit++)
        {
            if ((buttons & (1u << bit)) != 0)
            {
                pressed.Add("Joy_" + (bit + 1));
            }
        }

        if (pov is >= 0 and < 36000)
        {
            // Each direction covers 135 degrees, so a diagonal (45, 135...) is two directions.
            if (pov > 29250 || pov < 6750)
            {
                pressed.Add("Joy_POV1Up");
            }

            if (pov is > 2250 and < 15750)
            {
                pressed.Add("Joy_POV1Right");
            }

            if (pov is > 11250 and < 24750)
            {
                pressed.Add("Joy_POV1Down");
            }

            if (pov is > 20250 and < 33750)
            {
                pressed.Add("Joy_POV1Left");
            }
        }

        var scaled = new Dictionary<string, double>(StringComparer.Ordinal);
        foreach ((string axis, uint value, uint min, uint max) in axes)
        {
            if (max > min)
            {
                scaled["Joy_" + axis] = Math.Clamp((value - (double)min) / (max - min), 0, 1);
            }
        }

        return new ControllerState(id, pressed, scaled, slot);
    }

    /// <summary>An XInput pad (<paramref name="index"/> 0-3): its buttons, the triggers past half as buttons, the sticks scaled to 0-1.</summary>
    public static ControllerState Pad(int index, ushort buttons, byte leftTrigger, byte rightTrigger, short leftX, short leftY, short rightX, short rightY)
    {
        var pressed = new HashSet<string>(PadButtons.Where(b => (buttons & b.Bit) != 0).Select(b => b.Key), StringComparer.Ordinal);
        if (leftTrigger > 127)
        {
            pressed.Add("GamePad_LTrigger");
        }

        if (rightTrigger > 127)
        {
            pressed.Add("GamePad_RTrigger");
        }

        static double stick(short value) => (value + 32768.0) / 65535.0;
        var axes = new Dictionary<string, double>(StringComparer.Ordinal)
        {
            ["GamePad_LStickX"] = stick(leftX),
            ["GamePad_LStickY"] = stick(leftY),
            ["GamePad_RStickX"] = stick(rightX),
            ["GamePad_RStickY"] = stick(rightY),
        };
        return new ControllerState(PadPrefix + (index + 1), pressed, axes);
    }
}

/// <summary>
/// The real controllers (v0.12.1): WinMM joysticks 0-15 (<c>joyGetPosEx</c>; 32 buttons and one hat each, decision
/// 2026-12-19) and XInput pads 0-3. Device capabilities are read again every couple of seconds, so a stick plugged in
/// while the test runs shows up. Only the app uses it; tests use their own source. Every WinMM and XInput call runs on
/// one dedicated thread, shared by all instances: WinMM re-reads its devices when one is plugged in, and calling it from
/// changing thread-pool threads then corrupted the heap (rc4 crashed when a controller was connected after start).
/// </summary>
internal sealed class WinMmXInputSource : IControllerSource
{
    private const int MaxJoysticks = 16;
    private const int CapsEvery = 40;
    private const uint JoyReturnAll = 0xFF;
    private const uint HasZ = 0x01;
    private const uint HasR = 0x02;
    private const uint HasU = 0x04;
    private const uint HasV = 0x08;
    private const uint HasPov = 0x10;
    private const uint HasPovContinuous = 0x40;
    private const uint JoyReturnPovContinuous = 0x200;

    private readonly JoyCaps?[] caps = new JoyCaps?[MaxJoysticks];
    private int polls;
    private bool noXInput;

    private static readonly BlockingCollection<Action> Work = [];

    private static readonly Lazy<Thread> Worker = new(() =>
    {
        var thread = new Thread(() =>
        {
            foreach (Action action in Work.GetConsumingEnumerable())
            {
                action();
            }
        })
        { IsBackground = true, Name = "Controllers" };
        thread.Start();
        return thread;
    });

    /// <summary>Reads the controllers on the controller thread and waits for it (call it off the UI thread).</summary>
    public IReadOnlyList<ControllerState> Poll()
    {
        _ = Worker.Value;
        var done = new TaskCompletionSource<IReadOnlyList<ControllerState>>(TaskCreationOptions.RunContinuationsAsynchronously);
        Work.Add(() =>
        {
            try
            {
                done.SetResult(pollHere());
            }
            catch (Exception ex)
            {
                done.SetException(ex);
            }
        });
        return done.Task.GetAwaiter().GetResult();
    }

    /// <summary>One read of every joystick and pad; only on the controller thread.</summary>
    private IReadOnlyList<ControllerState> pollHere()
    {
        var states = new List<ControllerState>();
        bool refresh = this.polls++ % CapsEvery == 0;
        for (uint index = 0; index < MaxJoysticks; index++)
        {
            try
            {
                if (refresh)
                {
                    var read = new JoyCaps();
                    this.caps[index] = joyGetDevCapsW(index, ref read, (uint)Marshal.SizeOf<JoyCaps>()) == 0 ? read : null;
                }

                if (this.caps[index] is not JoyCaps c)
                {
                    continue;
                }

                // The continuous hat position where the device has one, so diagonals (4500...) come through.
                uint flags = JoyReturnAll | ((c.Caps & HasPovContinuous) != 0 ? JoyReturnPovContinuous : 0);
                var info = new JoyInfoEx { Size = (uint)Marshal.SizeOf<JoyInfoEx>(), Flags = flags };
                if (joyGetPosEx(index, ref info) != 0)
                {
                    continue;
                }

                var axes = new List<(string, uint, uint, uint)> { ("XAxis", info.X, c.XMin, c.XMax), ("YAxis", info.Y, c.YMin, c.YMax) };
                if ((c.Caps & HasZ) != 0)
                {
                    axes.Add(("ZAxis", info.Z, c.ZMin, c.ZMax));
                }

                if ((c.Caps & HasR) != 0)
                {
                    axes.Add(("RZAxis", info.R, c.RMin, c.RMax));
                }

                if ((c.Caps & HasU) != 0)
                {
                    axes.Add(("UAxis", info.U, c.UMin, c.UMax));
                }

                if ((c.Caps & HasV) != 0)
                {
                    axes.Add(("VAxis", info.V, c.VMin, c.VMax));
                }

                int pov = (c.Caps & HasPov) != 0 ? (int)info.Pov : -1;
                states.Add(ControllerStates.Joystick(ControllerStates.Id(c.Mid, c.Pid), info.Buttons, pov, axes, (int)index));
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                break;
            }
        }

        for (uint index = 0; index < 4 && !this.noXInput; index++)
        {
            try
            {
                if (XInputGetState(index, out XInputState state) == 0)
                {
                    XInputGamepad g = state.Gamepad;
                    states.Add(ControllerStates.Pad((int)index, g.Buttons, g.LeftTrigger, g.RightTrigger, g.ThumbLX, g.ThumbLY, g.ThumbRX, g.ThumbRY));
                }
            }
            catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
            {
                this.noXInput = true;
            }
        }

        return states;
    }

    [DllImport("winmm.dll", EntryPoint = "joyGetDevCapsW", CharSet = CharSet.Unicode)]
    private static extern uint joyGetDevCapsW(nuint id, ref JoyCaps caps, uint size);

    [DllImport("winmm.dll")]
    private static extern uint joyGetPosEx(uint id, ref JoyInfoEx info);

    [DllImport("xinput1_4.dll")]
    private static extern uint XInputGetState(uint index, out XInputState state);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct JoyCaps
    {
        public ushort Mid;
        public ushort Pid;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
        public uint XMin;
        public uint XMax;
        public uint YMin;
        public uint YMax;
        public uint ZMin;
        public uint ZMax;
        public uint NumButtons;
        public uint PeriodMin;
        public uint PeriodMax;
        public uint RMin;
        public uint RMax;
        public uint UMin;
        public uint UMax;
        public uint VMin;
        public uint VMax;
        public uint Caps;
        public uint MaxAxes;
        public uint NumAxes;
        public uint MaxButtons;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string RegKey;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string OemVxD;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct JoyInfoEx
    {
        public uint Size;
        public uint Flags;
        public uint X;
        public uint Y;
        public uint Z;
        public uint R;
        public uint U;
        public uint V;
        public uint Buttons;
        public uint ButtonNumber;
        public uint Pov;
        public uint Reserved1;
        public uint Reserved2;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputGamepad
    {
        public ushort Buttons;
        public byte LeftTrigger;
        public byte RightTrigger;
        public short ThumbLX;
        public short ThumbLY;
        public short ThumbRX;
        public short ThumbRY;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct XInputState
    {
        public uint PacketNumber;
        public XInputGamepad Gamepad;
    }
}
