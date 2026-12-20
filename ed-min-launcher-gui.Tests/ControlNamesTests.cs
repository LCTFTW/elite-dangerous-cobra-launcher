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
    public void ShippedTable_PrimaryList_KnownControlsInTheirOwnTab()
    {
        ControlNames names = Shipped;
        Dictionary<string, string> tabOfSection = names.Tabs.SelectMany(t => t.Sections.Select(s => (Section: s.Id, Tab: t.Id))).ToDictionary(x => x.Section, x => x.Tab);

        Assert.NotEmpty(names.Primary);
        // The defaults: ship only, and short, so a glance tells which set it is (owner, rc2). The other entries only pair
        // an axis with its buttons for the Edit list window (v0.12.3).
        Assert.Equal(["ship"], names.Primary.Where(p => p.Default).Select(p => p.Tab).Distinct());
        Assert.InRange(names.Primary.Count(p => p.Default), 5, 12);
        Assert.Equal(names.Primary.Count(p => p.Default), PrimaryBindings.Defaults(names).Count);
        // No control in two entries: each pair is one toggle.
        Assert.Equal(names.Primary.Sum(p => p.Controls.Count), names.Primary.SelectMany(p => p.Controls).Distinct().Count());
        Assert.All(names.Primary, entry => Assert.All(entry.Controls, control =>
        {
            ControlInfo? info = names.For(control);
            Assert.NotNull(info);
            Assert.Equal(entry.Tab, tabOfSection[info.Section]);
        }));
        Assert.Equal(["YawAxisRaw", "YawLeftButton", "YawRightButton"], names.Primary.Single(p => p.Tab == "ship" && p.Name == "Yaw").Controls);
    }

    [Fact]
    public void Parse_Primary_KeepsGoodEntriesInOrder_SkipsBadOnes()
    {
        ControlNames names = ControlNames.Parse("""
            {
              "version": 1,
              "tabs": [ { "id": "ship", "name": "Ship", "preset": 1, "sections": [ { "id": "a", "name": "A" } ] } ],
              "controls": { "Yaw": { "section": "a", "name": "Yaw" } },
              "primary": [
                { "tab": "ship", "name": "Yaw", "controls": ["Yaw", "YawLeft", "Yaw", ""] },
                { "tab": "ship", "name": "Unknown control kept", "controls": ["NotInTable"], "default": false },
                { "tab": "nowhere", "name": "Bad tab", "controls": ["Yaw"] },
                { "tab": "ship", "name": "No controls", "controls": [] },
                { "tab": "ship", "controls": ["Yaw"] },
                null
              ]
            }
            """);

        Assert.Equal(2, names.Primary.Count);
        Assert.Equal([true, false], names.Primary.Select(p => p.Default));
        Assert.Equal(("ship", "Yaw"), (names.Primary[0].Tab, names.Primary[0].Name));
        Assert.Equal(["Yaw", "YawLeft"], names.Primary[0].Controls);
        Assert.Equal("Unknown control kept", names.Primary[1].Name);
        Assert.Equal(["NotInTable"], names.Primary[1].Controls);
        Assert.Contains("4 entries skipped", names.Problem);
    }

    [Fact]
    public void Parse_NoPrimary_EmptyListAndNoProblem()
    {
        ControlNames names = ControlNames.Parse("""{ "version": 1, "tabs": [], "controls": {} }""");

        Assert.Empty(names.Primary);
        Assert.Empty(names.Order);
        Assert.Null(names.Problem);
        Assert.Empty(ControlNames.Parse("not json").Primary);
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
        Assert.Equal(["Good"], names.Order);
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
    [InlineData("GamePad_LBumper", "LB")]
    [InlineData("GamePad_FaceDown", "A")]
    [InlineData("GamePad_FaceRight", "B")]
    [InlineData("GamePad_FaceLeft", "X")]
    [InlineData("GamePad_FaceUp", "Y")]
    [InlineData("GamePad_RTrigger", "RT")]
    [InlineData("GamePad_LThumb", "Left stick press")]
    [InlineData("GamePad_RStickY", "Right stick Y")]
    [InlineData("GamePad_DPadUp", "D-pad up")]
    [InlineData("GamePad_Back", "View")]
    [InlineData("GamePad_Start", "Menu")]
    [InlineData("GamePad_SomethingNew", "Something New")]
    [InlineData("Joy_5", "Button 5")]
    [InlineData("Joy_29", "Button 29")]
    [InlineData("Joy_RZAxis", "RZ axis")]
    [InlineData("Joy_UAxis", "U axis")]
    [InlineData("Joy_POV1Up", "Hat 1 up")]
    [InlineData("Joy_POV2Left", "Hat 2 left")]
    [InlineData("Mouse_2", "Button 2")]
    [InlineData("Neg_Joy_XAxis", "X axis −")]
    [InlineData("Pos_Joy_RZAxis", "RZ axis +")]
    [InlineData("Pos_Mouse_YAxis", "Y axis +")]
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
    [InlineData("28DE11FF", "GamePad_FaceDown", "Gamepad (Steam Input)")]
    [InlineData("045E028E", "GamePad_FaceDown", "Gamepad")]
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

        Assert.Equal("Gamepad (Steam Input): LB + Keyboard Left Shift + RB", BindingText.Describe(binding, Devices));
        Assert.Equal("Keyboard: A", BindingText.Describe(new Binding(new InputKey("Keyboard", "Key_A"), []), DeviceNames.None));
    }

    [Fact]
    public void Axis_WithInverted() =>
        Assert.Equal("Gamepad (Steam Input): Right stick X (inverted)", BindingText.Describe(new AxisBinding(new InputKey("28DE11FF", "GamePad_RStickX"), true), Devices));

    [Fact]
    public void ButtonMaps_NameKeys_ForTheGameDevice_BindingsFolderWins()
    {
        using var temp = new TempFolder();
        string schemes = temp.Dir("ControlSchemes");
        string bindings = temp.Dir("Bindings");
        File.WriteAllText(Path.Combine(schemes, DeviceNames.FileName), """
            <Root><SaitekX52><PID>0255</PID><VID>06A3</VID></SaitekX52></Root>
            """);
        Directory.CreateDirectory(Path.Combine(schemes, ButtonMaps.FolderName));
        Directory.CreateDirectory(Path.Combine(bindings, ButtonMaps.FolderName));
        File.WriteAllText(Path.Combine(schemes, ButtonMaps.FolderName, "SaitekX52.buttonMap"), """
            <Root><Joy_1>Trigger</Joy_1><Joy_2>Fire A</Joy_2><Joy_3>[x360A]</Joy_3><Joy_4> </Joy_4><Joy_XAxis>Stick X</Joy_XAxis></Root>
            """);
        File.WriteAllText(Path.Combine(bindings, ButtonMaps.FolderName, "SaitekX52.buttonMap"), "<Root><Joy_2>Missile</Joy_2></Root>");
        File.WriteAllText(Path.Combine(bindings, ButtonMaps.FolderName, "Broken.buttonMap"), "<Root>");

        DeviceNames devices = DeviceNames.Load(schemes, bindings);

        Assert.Equal("Saitek X52: Trigger", BindingText.Describe(new Binding(new InputKey("06A30255", "Joy_1"), []), devices));
        Assert.Equal("Saitek X52: Missile", BindingText.Describe(new Binding(new InputKey("SaitekX52", "Joy_2"), []), devices));
        Assert.Equal("Saitek X52: Button 3", BindingText.Describe(new Binding(new InputKey("SaitekX52", "Joy_3"), []), devices));
        Assert.Equal("Saitek X52: Button 4", BindingText.Describe(new Binding(new InputKey("SaitekX52", "Joy_4"), []), devices));
        Assert.Equal("Saitek X52: Stick X + (inverted)", BindingText.Describe(new AxisBinding(new InputKey("SaitekX52", "Pos_Joy_XAxis"), true), devices));
        Assert.Equal("Device 231D0200: Button 1", BindingText.Describe(new Binding(new InputKey("231D0200", "Joy_1"), []), devices));
    }

    [Fact]
    public void ButtonMaps_NoFolders_NoNames()
    {
        using var temp = new TempFolder();

        Assert.Null(ButtonMaps.Load(temp.Path, null).Name("SaitekX52", "Joy_1"));
        Assert.Null(ButtonMaps.Load(null, Path.Combine(temp.Path, "missing")).Name("SaitekX52", "Joy_1"));
    }

    [Fact]
    public void Lookup_Order_Yours_Game_Windows_Table_Id()
    {
        var table = DeviceTable.Parse("""{ "version": 1, "vendors": { "231D": "VKB", "12": "bad" }, "devices": { "231D0201": "VKB Gladiator (left)", "0001": "bad" } }""");
        var windows = new Dictionary<string, string> { ["231D0200"] = "VKB-Sim Gladiator EVO R", ["06A30255"] = "Windows X52" };
        DeviceNames devices = Devices.With(NameMap.Create([new("SaitekX52", "My X52"), new("3344AAAA", "My Virpil")]), windows.GetValueOrDefault, table);

        Assert.Equal(("My X52", DeviceNameSource.Yours), devices.Lookup("06A30255"));
        Assert.Equal(("My X52", DeviceNameSource.Yours), devices.Lookup("SaitekX52"));
        Assert.Equal(("My Virpil", DeviceNameSource.Yours), devices.Lookup("3344AAAA"));
        Assert.Equal(("Gamepad", DeviceNameSource.Game), devices.Lookup("045E028E"));
        Assert.Equal(("VKB-Sim Gladiator EVO R", DeviceNameSource.Windows), devices.Lookup("231D0200"));
        Assert.Equal(("VKB Gladiator (left)", DeviceNameSource.Table), devices.Lookup("231D0201"));
        Assert.Equal(("VKB device 0203", DeviceNameSource.Table), devices.Lookup("231d0203"));
        Assert.Equal(("Device 12340000", DeviceNameSource.None), devices.Lookup("12340000"));
        Assert.Equal("VKB-Sim Gladiator EVO R: Button 10", BindingText.Describe(new Binding(new InputKey("231D0200", "Joy_10"), []), devices));
    }

    [Theory]
    [InlineData("{ \"version\": 2 }", "newer launcher")]
    [InlineData("{ nope", "is broken")]
    [InlineData("null", "is empty")]
    public void DeviceTable_Problems(string text, string problem)
    {
        DeviceTable table = DeviceTable.Parse(text);
        Assert.Contains(problem, table.Problem);
        Assert.Null(table.Name("231D0200"));
    }

    [Fact]
    public void DeviceTable_Shipped_LoadsWithoutProblems()
    {
        DeviceTable table = DeviceTable.Load(Path.Combine(AppContext.BaseDirectory, DeviceTable.FileName));
        Assert.Null(table.Problem);
        Assert.Equal("VKB device 0200", table.Name("231D0200"));
        Assert.Contains("is missing", DeviceTable.Load(Path.Combine(AppContext.BaseDirectory, "nope.json")).Problem);
    }

    [Fact]
    public void DeviceList_Broken_IsNone() =>
        Assert.Equal("Device 06A3075C", DeviceNames.Parse("<Root").Describe(new InputKey("06A3075C", "Joy_1")));
}
