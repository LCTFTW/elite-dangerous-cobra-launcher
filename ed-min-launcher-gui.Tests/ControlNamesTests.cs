namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="ControlNames"/> (the shipped table and made-up ones), <see cref="DeviceNames"/> and <see cref="BindingText"/>.</summary>
public sealed class ControlNamesTests
{
    private static ControlNames Shipped => ControlNames.Load(Path.Combine(AppContext.BaseDirectory, ControlNames.FileName));

    [Fact]
    public void ShippedTable_LoadsWithoutProblems_FourTabsOnePerPresetLine()
    {
        ControlNames names = Shipped;

        Assert.Null(names.Problem);
        Assert.Equal(["General controls", "Ship controls", "SRV controls", "On foot controls"], names.Tabs.Select(t => t.Name));
        Assert.Equal([0, 1, 2, 3], names.Tabs.Select(t => t.Preset));
        Assert.Equal(new ControlInfo("flight-rotation", "Yaw left"), names.For("YawLeftButton"));
        Assert.Equal("Galaxy map", names.For("GalaxyMapOpen")!.Name);
        Assert.Null(names.For("NotAControl"));
    }

    [Fact]
    public void ShippedTable_EverySectionHasControls()
    {
        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, ControlNames.FileName)));
        HashSet<string?> used = [.. json.RootElement.GetProperty("controls").EnumerateObject().Select(c => c.Value.GetProperty("section").GetString())];

        Assert.All(Shipped.Tabs.SelectMany(t => t.Sections), section => Assert.Contains(section.Id, used));
    }

    [Fact]
    public void Parse_SkipsBadEntries_AndSaysSo()
    {
        ControlNames names = ControlNames.Parse("""
            {
              "version": 1,
              "tabs": [
                { "id": "ship", "name": "Ship", "preset": 9, "sections": [ { "id": "a", "name": "A" }, { "id": "a", "name": "Twice" }, { "name": "No id" } ] },
                { "name": "No id" }
              ],
              "controls": {
                "Good": { "section": "a", "name": "Good one" },
                "Lost": { "section": "nowhere", "name": "Lost" },
                "Nameless": { "section": "a" },
                "Null": null
              }
            }
            """);

        ControlTab tab = Assert.Single(names.Tabs);
        Assert.Equal(3, tab.Preset);
        Assert.Equal([new ControlSection("a", "A")], tab.Sections);
        Assert.Equal(new ControlInfo("a", "Good one"), names.For("Good"));
        Assert.Null(names.For("Lost"));
        Assert.Contains("6 entries skipped", names.Problem);
    }

    [Theory]
    [InlineData("not json", "is broken")]
    [InlineData("null", "is empty")]
    [InlineData("""{ "version": 2 }""", "newer launcher")]
    public void Parse_Unusable_NoTabsAndAProblem(string text, string problem)
    {
        ControlNames names = ControlNames.Parse(text);

        Assert.Empty(names.Tabs);
        Assert.Contains(problem, names.Problem);
    }

    [Fact]
    public void Load_MissingFile_NoTabs()
    {
        using var temp = new TempFolder();

        Assert.Contains("is missing", ControlNames.Load(temp.File(ControlNames.FileName)).Problem);
    }

    [Theory]
    [InlineData("Key_A", "A")]
    [InlineData("Key_LeftShift", "Left Shift")]
    [InlineData("Key_Numpad_7", "Numpad 7")]
    [InlineData("Key_F12", "F12")]
    [InlineData("GamePad_LBumper", "L Bumper")]
    [InlineData("GamePad_DPadUp", "D Pad Up")]
    [InlineData("Joy_5", "Button 5")]
    [InlineData("Joy_RZAxis", "RZ Axis")]
    [InlineData("Joy_POV1Up", "POV1 Up")]
    [InlineData("Mouse_2", "Button 2")]
    [InlineData("Neg_Joy_XAxis", "X Axis −")]
    [InlineData("Pos_Mouse_YAxis", "Y Axis +")]
    [InlineData("Odd", "Odd")]
    [InlineData("Key_", "Key_")]
    public void Key_InPlainWords(string key, string expected) => Assert.Equal(expected, BindingText.Key(key));

    private static readonly DeviceNames Devices = DeviceNames.Parse("""
        <Root>
          <GamePad><PID>028E</PID><VID>045E</VID></GamePad>
          <SaitekX52><PID>0255</PID><VID>06A3</VID><Alternative><PID>075C</PID><VID>06A3</VID></Alternative></SaitekX52>
        </Root>
        """);

    [Theory]
    [InlineData("Keyboard", "Key_A", "Keyboard")]
    [InlineData("Mouse", "Mouse_1", "Mouse")]
    [InlineData("28DE11FF", "GamePad_FaceDown", "Gamepad")]
    [InlineData("GamePad", "Joy_1", "Gamepad")]
    [InlineData("SaitekX52", "Joy_1", "Saitek X52")]
    [InlineData("06A3075C", "Joy_1", "Saitek X52")]
    [InlineData("231D0200", "Joy_1", "Device 231D0200")]
    public void Device_Names(string device, string key, string expected) =>
        Assert.Equal(expected, Devices.Describe(new InputKey(device, key)));

    [Fact]
    public void Binding_WithModifiers_OnTheSameAndAnotherDevice()
    {
        var binding = new Binding(new InputKey("28DE11FF", "GamePad_RBumper"),
            [new InputKey("28DE11FF", "GamePad_LBumper"), new InputKey("Keyboard", "Key_LeftShift")]);

        Assert.Equal("Gamepad: L Bumper + Keyboard Left Shift + R Bumper", BindingText.Describe(binding, Devices));
        Assert.Equal("Keyboard: A", BindingText.Describe(new Binding(new InputKey("Keyboard", "Key_A"), []), DeviceNames.None));
    }

    [Fact]
    public void Axis_WithInverted() =>
        Assert.Equal("Gamepad: R Stick X (inverted)", BindingText.Describe(new AxisBinding(new InputKey("28DE11FF", "GamePad_RStickX"), true), Devices));

    [Fact]
    public void DeviceList_Broken_IsNone() =>
        Assert.Equal("Device 06A3075C", DeviceNames.Parse("<Root").Describe(new InputKey("06A3075C", "Joy_1")));
}
