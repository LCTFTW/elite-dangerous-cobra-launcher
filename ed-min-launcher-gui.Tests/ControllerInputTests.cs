namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="ControllerStates"/> and <see cref="InputWatcher"/> on made-up readings: no real controller.</summary>
public class ControllerInputTests
{
    private static ControllerState stick(uint buttons = 0, int pov = -1, uint x = 500, uint z = 0) =>
        ControllerStates.Joystick("231D0200", buttons, pov, [("XAxis", x, 0, 1000), ("ZAxis", z, 0, 1000)]);

    [Fact]
    public void Id_IsVendorThenProduct_InHex() => Assert.Equal("231D0200", ControllerStates.Id(0x231D, 0x0200));

    [Fact]
    public void Joystick_ButtonsAreOneBased_AxesScaled()
    {
        ControllerState state = ControllerStates.Joystick("231D0200", 0b1000000001 | 0x80000000, -1, [("XAxis", 250, 0, 1000), ("RZAxis", 5, 10, 10)]);

        Assert.Equal(["Joy_1", "Joy_10", "Joy_32"], state.Pressed.Order());
        Assert.Equal(0.25, state.Axes["Joy_XAxis"]);
        Assert.False(state.Axes.ContainsKey("Joy_RZAxis"));
        Assert.False(state.IsPad);
    }

    [Theory]
    [InlineData(0, new[] { "Joy_POV1Up" })]
    [InlineData(4500, new[] { "Joy_POV1Right", "Joy_POV1Up" })]
    [InlineData(9000, new[] { "Joy_POV1Right" })]
    [InlineData(13500, new[] { "Joy_POV1Down", "Joy_POV1Right" })]
    [InlineData(18000, new[] { "Joy_POV1Down" })]
    [InlineData(27000, new[] { "Joy_POV1Left" })]
    [InlineData(31500, new[] { "Joy_POV1Left", "Joy_POV1Up" })]
    [InlineData(65535, new string[0])]
    [InlineData(-1, new string[0])]
    public void Joystick_Hat_Directions(int pov, string[] expected) =>
        Assert.Equal(expected, ControllerStates.Joystick("231D0200", 0, pov, []).Pressed.Order());

    [Fact]
    public void Pad_Buttons_TriggersPastHalf_Sticks()
    {
        ControllerState state = ControllerStates.Pad(1, 0x1000 | 0x0100 | 0x0001, 200, 100, short.MaxValue, 0, short.MinValue, 0);

        Assert.Equal("XInput2", state.Id);
        Assert.True(state.IsPad);
        Assert.Equal(["GamePad_DPadUp", "GamePad_FaceDown", "GamePad_LBumper", "GamePad_LTrigger"], state.Pressed.Order());
        Assert.Equal(1.0, state.Axes["GamePad_LStickX"]);
        Assert.Equal(0.0, state.Axes["GamePad_RStickX"]);
        Assert.Equal(0.5, state.Axes["GamePad_LStickY"], 3);
    }

    [Fact]
    public void Watcher_FirstSnapshotSetsTheStart_ThenOnlyNewPresses()
    {
        var watcher = new InputWatcher();

        Assert.Empty(watcher.Next([stick(buttons: 1)]));                     // held when the test starts: not counted
        Assert.Empty(watcher.Next([stick(buttons: 1)]));
        Assert.Equal([new ControllerInput("231D0200", "Joy_2")], watcher.Next([stick(buttons: 3)]));
        Assert.Empty(watcher.Next([stick(buttons: 3)]));
        Assert.Empty(watcher.Next([stick(buttons: 0)]));
        Assert.Equal([new ControllerInput("231D0200", "Joy_1"), new ControllerInput("231D0200", "Joy_2")], watcher.Next([stick(buttons: 3)]));
        Assert.Equal([new ControllerInput("231D0200", "Joy_POV1Up")], watcher.Next([stick(buttons: 3, pov: 0)]));
    }

    [Fact]
    public void Watcher_AxisCountsOnceItMovesFar_AgainOnlyAfterComingBack()
    {
        var watcher = new InputWatcher();
        watcher.Next([stick(x: 500, z: 0)]);

        Assert.Empty(watcher.Next([stick(x: 800, z: 300)]));
        Assert.Equal([new ControllerInput("231D0200", "Joy_XAxis", "Pos_Joy_XAxis"), new ControllerInput("231D0200", "Joy_ZAxis", "Pos_Joy_ZAxis")],
            watcher.Next([stick(x: 900, z: 400)]));
        Assert.Empty(watcher.Next([stick(x: 1000, z: 1000)]));
        Assert.Empty(watcher.Next([stick(x: 400, z: 1000)]));                // back near the start: armed again
        Assert.Equal([new ControllerInput("231D0200", "Joy_XAxis", "Neg_Joy_XAxis")], watcher.Next([stick(x: 100, z: 1000)]));
    }

    [Fact]
    public void Watcher_DeviceConnectedLater_StartsFromItsFirstSnapshot()
    {
        var watcher = new InputWatcher();
        watcher.Next([stick()]);
        ControllerState pad = ControllerStates.Pad(0, 0x1000, 0, 0, 0, 0, 0, 0);

        Assert.Empty(watcher.Next([stick(), pad]));
        Assert.Equal([new ControllerInput("XInput1", "GamePad_FaceRight")], watcher.Next([stick(), ControllerStates.Pad(0, 0x3000, 0, 0, 0, 0, 0, 0)]));
    }

    [Fact]
    public void Watcher_TwoIdenticalSticks_AreToldApartBySlot()
    {
        var watcher = new InputWatcher();
        ControllerState a(uint buttons) => ControllerStates.Joystick("044FB10A", buttons, -1, [], slot: 0);
        ControllerState b(uint buttons) => ControllerStates.Joystick("044FB10A", buttons, -1, [], slot: 1);
        watcher.Next([a(1), b(0)]);

        Assert.Empty(watcher.Next([a(1), b(0)]));
        Assert.Empty(watcher.Next([a(1), b(0)]));
        Assert.Equal([new ControllerInput("044FB10A", "Joy_2")], watcher.Next([a(1), b(2)]));
    }

    [Fact]
    public void Watcher_DeviceThatCameBack_StartsAfresh()
    {
        var watcher = new InputWatcher();
        watcher.Next([stick(z: 0)]);
        watcher.Next([]);                                                    // unplugged

        Assert.Empty(watcher.Next([stick(buttons: 1, z: 1000)]));            // back with the throttle up and a button held
        Assert.Empty(watcher.Next([stick(buttons: 1, z: 1000)]));
    }

    [Fact]
    public void DeviceTable_IdsInTwoCases_LaterWins_NoThrow() =>
        Assert.Equal("Second", DeviceTable.Parse("""{ "version": 1, "devices": { "231D0200": "First", "231d0200": "Second" } }""").Name("231D0200"));

    [Fact]
    public void Input_Describe_UsesTheHalfForAnAxis()
    {
        DeviceNames names = DeviceNames.None.With(NameMap.Create([new("231D0200", "Right stick")]));

        Assert.Equal("Right stick: Button 10", new ControllerInput("231D0200", "Joy_10").Describe(names));
        Assert.Equal("Right stick: X axis −", new ControllerInput("231D0200", "Joy_XAxis", "Neg_Joy_XAxis").Describe(names));
        Assert.Equal("Gamepad: A", new ControllerInput("XInput1", "GamePad_FaceDown").Describe(names));
    }

    [Fact]
    public void DeviceEntries_UsedThenConnected_MatchedByIdOrGameName_PadsLeftOut()
    {
        DeviceNames names = DeviceNames.Parse("<Root><SaitekX52><PID>0255</PID><VID>06A3</VID></SaitekX52><GamePad><PID>02FF</PID><VID>045E</VID></GamePad></Root>");
        ControllerState[] connected =
        [
            ControllerStates.Joystick("231D0200", 0, -1, []),
            ControllerStates.Joystick("06A30255", 0, -1, []),
            ControllerStates.Joystick("33440001", 0, -1, []),
            ControllerStates.Pad(0, 0, 0, 0, 0, 0, 0, 0),
            ControllerStates.Joystick("045E02FF", 0, -1, []),
        ];

        List<DeviceEntry> entries = ControlViewer.DeviceEntries(["231D0200", "231D0201", "SaitekX52"], connected, names, NameMap.Create([new("231D0200", "Right stick")]));

        Assert.Equal(["231D0200", "231D0201", "SaitekX52", "33440001"], entries.Select(e => e.Device));
        Assert.Equal([true, false, true, true], entries.Select(e => e.Connected));
        Assert.Equal("Right stick", entries[0].Yours);
        Assert.Equal(("Saitek X52", DeviceNameSource.Game), (entries[2].Name, entries[2].Source));
        Assert.Equal(("Device 33440001", DeviceNameSource.None), (entries[3].Name, entries[3].Source));
    }

    [Theory]
    [InlineData(Keys.A, false, "Key_A")]
    [InlineData(Keys.D7, false, "Key_7")]
    [InlineData(Keys.NumPad3, false, "Key_Numpad_3")]
    [InlineData(Keys.F12, false, "Key_F12")]
    [InlineData(Keys.ShiftKey, false, "Key_LeftShift")]
    [InlineData(Keys.ShiftKey, true, "Key_RightShift")]
    [InlineData(Keys.ControlKey, true, "Key_RightControl")]
    [InlineData(Keys.Menu, false, "Key_LeftAlt")]
    [InlineData(Keys.Up, false, "Key_UpArrow")]
    [InlineData(Keys.PageDown, false, "Key_PageDown")]
    [InlineData(Keys.Back, false, "Key_Backspace")]
    [InlineData(Keys.OemOpenBrackets, false, "Key_LeftBracket")]
    [InlineData(Keys.Oem5, false, "Key_BackSlash")]
    [InlineData(Keys.Add, false, "Key_Numpad_Add")]
    [InlineData(Keys.Space, false, "Key_Space")]
    [InlineData(Keys.LWin, false, null)]
    public void Keyboard_GameNames(Keys key, bool right, string? expected) => Assert.Equal(expected, KeyboardMouse.Key(key, right));

    [Fact]
    public void Mouse_ButtonsAndWheel()
    {
        Assert.Equal("Mouse_1", KeyboardMouse.MouseButton(MouseButtons.Left));
        Assert.Equal("Mouse_2", KeyboardMouse.MouseButton(MouseButtons.Right));
        Assert.Equal("Mouse_5", KeyboardMouse.MouseButton(MouseButtons.XButton2));
        Assert.Null(KeyboardMouse.MouseButton(MouseButtons.None));
        Assert.Equal(new ControllerInput("Mouse", "Mouse_ZAxis", "Pos_Mouse_ZAxis"), KeyboardMouse.Wheel(120));
        Assert.Equal("Mouse: Wheel −", KeyboardMouse.Wheel(-120).Describe(DeviceNames.None));
        Assert.Equal("Keyboard: Left Shift", new ControllerInput("Keyboard", "Key_LeftShift").Describe(DeviceNames.None));
    }
}
