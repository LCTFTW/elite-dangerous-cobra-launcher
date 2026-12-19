namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="ControlTree"/> on a made-up table and made-up presets in temp folders.</summary>
public sealed class ControlTreeTests : IDisposable
{
    private static readonly ControlNames Names = ControlNames.Parse("""
        {
          "version": 1,
          "tabs": [
            { "id": "general", "name": "General", "preset": 0, "sections": [ { "id": "ui", "name": "Interface" } ] },
            { "id": "ship", "name": "Ship", "preset": 1, "sections": [
                { "id": "throttle", "name": "Throttle" }, { "id": "rotation", "name": "Rotation" }, { "id": "empty", "name": "Empty" } ] },
            { "id": "srv", "name": "SRV", "preset": 2, "sections": [ { "id": "driving", "name": "Driving" } ] },
            { "id": "foot", "name": "On foot", "preset": 3, "sections": [ { "id": "move", "name": "Movement" } ] }
          ],
          "controls": {
            "UI_Up": { "section": "ui", "name": "UI up" },
            "YawLeftButton": { "section": "rotation", "name": "Yaw left" },
            "PitchUpButton": { "section": "rotation", "name": "Pitch up" },
            "SetSpeedZero": { "section": "throttle", "name": "All stop" },
            "SteerLeftButton": { "section": "driving", "name": "Steer left" },
            "HumanoidForwardButton": { "section": "move", "name": "Forward" }
          }
        }
        """);

    private const string Custom = """
        <Root PresetName="Custom" MajorVersion="4" MinorVersion="2">
          <UI_Up><Primary Device="Keyboard" Key="Key_W" /><Secondary Device="{NoDevice}" Key="" /></UI_Up>
          <YawLeftButton><Primary Device="Keyboard" Key="Key_A" /><Secondary Device="{NoDevice}" Key="" /></YawLeftButton>
          <SetSpeedZero><Primary Device="Keyboard" Key="Key_X"><Modifier Device="Keyboard" Key="Key_LeftShift" /></Primary><Secondary Device="{NoDevice}" Key="" /></SetSpeedZero>
          <PitchUpButton><Primary Device="{NoDevice}" Key="" /><Secondary Device="{NoDevice}" Key="" /></PitchUpButton>
          <SteerLeftButton><Primary Device="Keyboard" Key="Key_J" /><Secondary Device="{NoDevice}" Key="" /></SteerLeftButton>
          <BrandNewControl><Primary Device="Keyboard" Key="Key_N" /><Secondary Device="{NoDevice}" Key="" /></BrandNewControl>
        </Root>
        """;

    private const string BuiltIn = """
        <Root PresetName="Pad" MajorVersion="1" MinorVersion="0">
          <UI_Up><Primary Device="GamePad" Key="GamePad_DPadUp" /><Secondary Device="{NoDevice}" Key="" /></UI_Up>
          <OldOnlyControl><Primary Device="GamePad" Key="GamePad_Back" /><Secondary Device="{NoDevice}" Key="" /></OldOnlyControl>
        </Root>
        """;

    private readonly TempFolder temp = new();
    private readonly string bindings;
    private readonly string schemes;

    public ControlTreeTests()
    {
        this.bindings = this.temp.Dir("Bindings");
        this.schemes = this.temp.Dir("ControlSchemes");
        File.WriteAllText(Path.Combine(this.bindings, "Custom.4.2.binds"), Custom);
        File.WriteAllText(Path.Combine(this.schemes, "Pad.binds"), BuiltIn);
        File.WriteAllText(Path.Combine(this.bindings, "StartPreset.4.start"), "Pad\nCustom\nCustom\nMissing\n");
    }

    public void Dispose() => this.temp.Dispose();

    private IReadOnlyList<TabNode> build(string? schemes = "") =>
        ControlTree.Build(Names, this.bindings, schemes == "" ? this.schemes : schemes, DeviceNames.None);

    [Fact]
    public void EachTab_FollowsItsPreset_BuiltInOnesFromTheGameFolder()
    {
        IReadOnlyList<TabNode> tabs = build();

        Assert.Equal(["General (Pad, built-in)", "Ship (Custom)", "SRV (Custom)", "On foot (Missing)", "Other (Custom)"], tabs.Select(t => t.Title));
        Assert.Equal("UI up: Gamepad: D Pad Up", tabs[0].Sections.Single().Controls.Single().Text);
    }

    [Fact]
    public void Sections_InTableOrder_ControlsInFileOrder_EmptySectionsDropped()
    {
        TabNode ship = build()[1];

        Assert.Equal(["Throttle", "Rotation"], ship.Sections.Select(s => s.Name));
        Assert.Equal(["Keyboard: Left Shift + X"], ship.Sections[0].Controls.Single().Bindings);
        Assert.Equal(["Yaw left: Keyboard: A", "Pitch up: not bound"], ship.Sections[1].Controls.Select(c => c.Text));
        Assert.Null(ship.Problem);
    }

    [Fact]
    public void MissingPreset_TabSaysSo()
    {
        TabNode foot = build()[3];

        Assert.Empty(foot.Sections);
        Assert.Equal("Preset Missing wasn't found.", foot.Problem);
    }

    [Fact]
    public void NoGameFolder_BuiltInTabsSaySo()
    {
        TabNode general = build(schemes: null)[0];

        Assert.Empty(general.Sections);
        Assert.Contains("the game folder isn't set", general.Problem);
    }

    [Fact]
    public void UnknownControls_GoToOther_FromTheCustomPreset()
    {
        TabNode other = build()[^1];

        Assert.Equal(ControlTree.OtherName, other.Name);
        ControlRow row = other.Sections.Single().Controls.Single();
        Assert.Equal("Brand New Control", row.Name);
        Assert.Equal("BrandNewControl", row.RawName);
    }

    [Fact]
    public void NoStartPreset_EveryTabSaysSo_NoOther()
    {
        File.Delete(Path.Combine(this.bindings, "StartPreset.4.start"));

        IReadOnlyList<TabNode> tabs = build();

        Assert.Equal(4, tabs.Count);
        Assert.All(tabs, t => Assert.StartsWith("No preset is set", t.Problem));
    }

    [Fact]
    public void StartPresetLocked_EveryTabSaysSo_NoThrow()
    {
        using var locked = new FileStream(Path.Combine(this.bindings, "StartPreset.4.start"), FileMode.Open, FileAccess.Read, FileShare.None);

        IReadOnlyList<TabNode> tabs = build();

        Assert.Equal(4, tabs.Count);
        Assert.All(tabs, t => Assert.StartsWith("StartPreset.4.start couldn't be read", t.Problem));
    }

    [Fact]
    public void BrokenPreset_TabSaysSo()
    {
        File.WriteAllText(Path.Combine(this.bindings, "Custom.4.2.binds"), "<Root");

        TabNode ship = build()[1];

        Assert.StartsWith("Custom.4.2.binds couldn't be read: Not a bindings file", ship.Problem);
    }

    [Theory]
    [InlineData("yaw", new[] { "Yaw left" })]
    [InlineData("YAWLEFT", new[] { "Yaw left" })]
    [InlineData("shift x", new[] { "All stop" })]
    [InlineData("keyboard", new[] { "All stop", "Yaw left", "Steer left", "Brand New Control" })]
    [InlineData("keyboard a", new[] { "All stop", "Yaw left" })]
    [InlineData("pad", new[] { "UI up" })]
    [InlineData("nothing matches", new string[0])]
    public void Filter_ByNameGameNameOrBinding_AllWords(string text, string[] expected)
    {
        IReadOnlyList<TabNode> filtered = ControlTree.Filter(build(), text, hideUnbound: false);

        Assert.Equal(expected, filtered.SelectMany(t => t.Sections).SelectMany(s => s.Controls).Select(c => c.Name));
        Assert.DoesNotContain(filtered, t => t.Problem != null);
    }

    [Fact]
    public void Filter_HideUnbound_KeepsProblemTabsWhenNotSearching()
    {
        IReadOnlyList<TabNode> filtered = ControlTree.Filter(build(), "", hideUnbound: true);

        Assert.DoesNotContain(filtered.SelectMany(t => t.Sections).SelectMany(s => s.Controls), c => !c.IsBound);
        Assert.Contains(filtered, t => t.Name == "On foot");
        Assert.Equal(["Yaw left"], filtered[1].Sections[1].Controls.Select(c => c.Name));
    }
}
