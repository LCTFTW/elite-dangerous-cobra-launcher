namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="PrimaryBindings"/> on a made-up table and made-up presets in temp folders.</summary>
public sealed class PrimaryBindingsTests : IDisposable
{
    private static readonly ControlNames Names = ControlNames.Parse("""
        {
          "version": 1,
          "tabs": [
            { "id": "general", "name": "General", "preset": 0, "sections": [ { "id": "ui", "name": "Interface" } ] },
            { "id": "ship", "name": "Ship", "preset": 1, "sections": [ { "id": "rotation", "name": "Rotation" }, { "id": "misc", "name": "Misc" } ] },
            { "id": "srv", "name": "SRV", "preset": 2, "sections": [ { "id": "driving", "name": "Driving" } ] },
            { "id": "foot", "name": "On foot", "preset": 3, "sections": [ { "id": "move", "name": "Movement" } ] }
          ],
          "controls": {
            "UI_Up": { "section": "ui", "name": "UI up" },
            "YawAxisRaw": { "section": "rotation", "name": "Yaw axis" },
            "YawLeftButton": { "section": "rotation", "name": "Yaw left" },
            "YawRightButton": { "section": "rotation", "name": "Yaw right" },
            "PitchAxisRaw": { "section": "rotation", "name": "Pitch" },
            "PitchUpButton": { "section": "rotation", "name": "Pitch up" },
            "RollAxisRaw": { "section": "rotation", "name": "Roll axis" },
            "RollLeftButton": { "section": "rotation", "name": "Roll left" },
            "UseBoostJuice": { "section": "misc", "name": "Boost" },
            "LandingGearToggle": { "section": "misc", "name": "Landing gear" },
            "DeployHardpointToggle": { "section": "misc", "name": "Hardpoints" },
            "SteerLeftButton": { "section": "driving", "name": "Steer left" },
            "SteerRightButton": { "section": "driving", "name": "Steer right" },
            "HumanoidJumpButton": { "section": "move", "name": "Jump" }
          },
          "primary": [
            { "tab": "ship", "name": "Yaw", "controls": ["YawAxisRaw", "YawLeftButton", "YawRightButton"] },
            { "tab": "srv", "name": "Steer", "controls": ["SteerLeftButton"] },
            { "tab": "ship", "name": "Pitch", "controls": ["PitchAxisRaw", "PitchUpButton"] },
            { "tab": "ship", "name": "Roll", "controls": ["RollAxisRaw", "RollLeftButton"] },
            { "tab": "ship", "name": "Boost", "controls": ["UseBoostJuice"] },
            { "tab": "ship", "name": "Landing gear", "controls": ["LandingGearToggle"] },
            { "tab": "ship", "name": "Hardpoints", "controls": ["DeployHardpointToggle"] },
            { "tab": "ship", "name": "Not in the table", "controls": ["SomeNewControl"] },
            { "tab": "srv", "name": "Steer right pair", "controls": ["SteerAxis", "SteerRightButton"], "default": false },
            { "tab": "foot", "name": "Jump", "controls": ["HumanoidJumpButton"] },
            { "tab": "general", "name": "UI up", "controls": ["UI_Up"] }
          ]
        }
        """);

    private const string Custom = """
        <Root PresetName="Custom" MajorVersion="4" MinorVersion="2">
          <YawAxisRaw><Binding Device="{NoDevice}" Key="" /><Inverted Value="0" /></YawAxisRaw>
          <YawLeftButton><Primary Device="Keyboard" Key="Key_A" /><Secondary Device="{NoDevice}" Key="" /></YawLeftButton>
          <YawRightButton><Primary Device="Keyboard" Key="Key_D" /><Secondary Device="{NoDevice}" Key="" /></YawRightButton>
          <PitchAxisRaw><Binding Device="28DE11FF" Key="GamePad_RStickY" /><Inverted Value="0" /></PitchAxisRaw>
          <PitchUpButton><Primary Device="{NoDevice}" Key="" /><Secondary Device="{NoDevice}" Key="" /></PitchUpButton>
          <RollAxisRaw><Binding Device="{NoDevice}" Key="" /><Inverted Value="0" /></RollAxisRaw>
          <RollLeftButton><Primary Device="{NoDevice}" Key="" /><Secondary Device="{NoDevice}" Key="" /></RollLeftButton>
          <UseBoostJuice><Primary Device="Keyboard" Key="Key_Tab" /><Secondary Device="Keyboard" Key="Key_B" /></UseBoostJuice>
          <LandingGearToggle><Primary Device="{NoDevice}" Key="" /><Secondary Device="{NoDevice}" Key="" /></LandingGearToggle>
          <SteerLeftButton><Primary Device="Keyboard" Key="Key_J" /><Secondary Device="{NoDevice}" Key="" /></SteerLeftButton>
        </Root>
        """;

    private const string BuiltIn = """
        <Root PresetName="Pad" MajorVersion="1" MinorVersion="0">
          <UI_Up><Primary Device="GamePad" Key="GamePad_DPadUp" /><Secondary Device="{NoDevice}" Key="" /></UI_Up>
        </Root>
        """;

    private readonly TempFolder temp = new();
    private readonly string bindings;
    private readonly string schemes;

    public PrimaryBindingsTests()
    {
        this.bindings = this.temp.Dir("Bindings");
        this.schemes = this.temp.Dir("ControlSchemes");
        File.WriteAllText(Path.Combine(this.bindings, "Custom.4.2.binds"), Custom);
        File.WriteAllText(Path.Combine(this.schemes, "Pad.binds"), BuiltIn);
        File.WriteAllText(Path.Combine(this.bindings, "StartPreset.4.start"), "Pad\nCustom\nCustom\nMissing\n");
    }

    public void Dispose() => this.temp.Dispose();

    private IReadOnlyList<PrimaryGroup> build() =>
        PrimaryBindings.Build(Names, ControlTree.Build(Names, this.bindings, this.schemes, DeviceNames.None));

    private static PrimaryRow row(IReadOnlyList<PrimaryGroup> groups, string group, string name) =>
        groups.Single(g => g.Name == group).Rows.Single(r => r.Name == name);

    [Fact]
    public void Groups_InTabOrder_RowsInGameOrder()
    {
        IReadOnlyList<PrimaryGroup> groups = build();

        Assert.Equal(["General", "Ship", "SRV", "On foot"], groups.Select(g => g.Name));
        Assert.Equal(["Yaw", "Pitch", "Roll", "Boost", "Landing gear", "Hardpoints"], groups[1].Rows.Select(r => r.Name));
    }

    [Fact]
    public void Alternatives_ButtonsOnly_CountAsBound_EachNamed()
    {
        PrimaryRow yaw = row(build(), "Ship", "Yaw");

        Assert.True(yaw.IsBound);
        Assert.Equal("Yaw left: Keyboard: A; Yaw right: Keyboard: D", yaw.Bindings);
        Assert.Equal("YawLeftButton", yaw.FocusControl);
    }

    [Fact]
    public void Alternatives_AxisOnly_CountAsBound_WithoutRepeatingTheActionsName()
    {
        PrimaryRow pitch = row(build(), "Ship", "Pitch");

        Assert.True(pitch.IsBound);
        Assert.Equal("Gamepad (Steam Input): Right stick Y", pitch.Bindings);
        Assert.DoesNotContain("Pitch", pitch.Bindings);
        Assert.Equal("PitchAxisRaw", pitch.FocusControl);
    }

    [Fact]
    public void NothingBound_IsAGap_FocusOnTheFirstControl()
    {
        IReadOnlyList<PrimaryGroup> groups = build();

        Assert.Equal(new PrimaryRow("Roll", PrimaryBindings.NotBound, false, "RollAxisRaw"), row(groups, "Ship", "Roll"));
        Assert.Equal(new PrimaryRow("Landing gear", PrimaryBindings.NotBound, false, "LandingGearToggle"), row(groups, "Ship", "Landing gear"));
    }

    [Fact]
    public void ControlMissingFromTheFile_CountsAsUnbound()
    {
        Assert.Equal(new PrimaryRow("Hardpoints", PrimaryBindings.NotBound, false, "DeployHardpointToggle"), row(build(), "Ship", "Hardpoints"));
    }

    [Fact]
    public void OneControl_BindingsJoinedWithoutItsName()
    {
        Assert.Equal("Keyboard: Tab | Keyboard: B", row(build(), "Ship", "Boost").Bindings);
    }

    [Fact]
    public void BuiltInPreset_ShowsThePresetsBindings()
    {
        PrimaryRow up = row(build(), "General", "UI up");

        Assert.True(up.IsBound);
        Assert.Equal("Gamepad: D-pad up", up.Bindings);
    }

    [Fact]
    public void TabWithAProblem_ShowsTheProblemAndNoRows()
    {
        PrimaryGroup foot = build().Single(g => g.Name == "On foot");

        Assert.Empty(foot.Rows);
        Assert.Contains("Missing", foot.Problem);
    }

    [Fact]
    public void NoStartPreset_EveryGroupSaysWhy()
    {
        File.Delete(Path.Combine(this.bindings, "StartPreset.4.start"));

        IReadOnlyList<PrimaryGroup> groups = build();

        Assert.Equal(4, groups.Count);
        Assert.All(groups, g => Assert.NotNull(g.Problem));
        Assert.False(PrimaryBindings.AnyRows(groups));
    }

    [Fact]
    public void Summary_CountsRowsOfGroupsWithoutProblems()
    {
        // Ship: Yaw, Pitch, Boost bound of 6; SRV: Steer 1 of 1; General: UI up 1 of 1; On foot has a problem.
        Assert.Equal("5 of 8 primary controls bound", PrimaryBindings.Summary(build()));
        Assert.True(PrimaryBindings.AnyRows(build()));
    }

    [Fact]
    public void TabsWithTheSameName_EachFindsItsOwnControls()
    {
        ControlNames twins = ControlNames.Parse("""
            {
              "version": 1,
              "tabs": [
                { "id": "general", "name": "Controls", "preset": 0, "sections": [ { "id": "ui", "name": "Interface" } ] },
                { "id": "ship", "name": "Controls", "preset": 1, "sections": [ { "id": "misc", "name": "Misc" } ] }
              ],
              "controls": { "UI_Up": { "section": "ui", "name": "UI up" }, "UseBoostJuice": { "section": "misc", "name": "Boost" } },
              "primary": [
                { "tab": "ship", "name": "Boost", "controls": ["UseBoostJuice"] },
                { "tab": "general", "name": "UI up", "controls": ["UI_Up"] }
              ]
            }
            """);

        IReadOnlyList<PrimaryGroup> groups = PrimaryBindings.Build(twins, ControlTree.Build(twins, this.bindings, this.schemes, DeviceNames.None));

        Assert.Equal("Gamepad: D-pad up", groups[0].Rows.Single().Bindings);
        Assert.Equal("Keyboard: Tab | Keyboard: B", groups[1].Rows.Single().Bindings);
    }

    [Fact]
    public void Catalog_EveryTableControl_PairsMergedAtTheirFirstControl_InGameOrder()
    {
        IReadOnlyList<PrimaryAction> catalog = PrimaryBindings.Catalog(Names);

        Assert.Equal(
            ["UI up", "Yaw", "Pitch", "Roll", "Boost", "Landing gear", "Hardpoints", "Steer", "Steer right pair", "Jump"],
            catalog.Select(a => a.Name));
        PrimaryAction yaw = catalog[1];
        Assert.Equal(("YawAxisRaw", "ship", "Ship", "Rotation"), (yaw.Id, yaw.TabId, yaw.Tab, yaw.Section));
        Assert.Equal(["YawAxisRaw", "YawLeftButton", "YawRightButton"], yaw.Controls);
        // A pair keeps only the controls the table knows; its id is the first of them.
        Assert.Equal("SteerRightButton", catalog[8].Id);
        Assert.Equal(["SteerRightButton"], catalog[8].Controls);
    }

    [Fact]
    public void Defaults_LeaveOutDefaultFalse_AndEntriesTheTableDoesntKnow()
    {
        Assert.Equal(
            ["YawAxisRaw", "SteerLeftButton", "PitchAxisRaw", "RollAxisRaw", "UseBoostJuice", "LandingGearToggle", "DeployHardpointToggle", "HumanoidJumpButton", "UI_Up"],
            PrimaryBindings.Defaults(Names));
    }

    [Fact]
    public void Build_WithAChosenList_OnlyThose_UnknownIdsIgnored()
    {
        IReadOnlyList<PrimaryGroup> groups = PrimaryBindings.Build(Names, ControlTree.Build(Names, this.bindings, this.schemes, DeviceNames.None),
            ["UseBoostJuice", "YawAxisRaw", "Gone"]);

        PrimaryGroup ship = Assert.Single(groups);
        Assert.Equal(["Yaw", "Boost"], ship.Rows.Select(r => r.Name));
        Assert.Empty(PrimaryBindings.Build(Names, ControlTree.Build(Names, this.bindings, this.schemes, DeviceNames.None), []));
    }

    [Fact]
    public void Filter_EveryWordInNameSectionTabOrControlNames()
    {
        IReadOnlyList<PrimaryAction> catalog = PrimaryBindings.Catalog(Names);

        Assert.Equal(["Yaw", "Pitch", "Roll"], PrimaryBindings.Filter(catalog, "rotation").Select(a => a.Name));
        Assert.Equal(["Yaw"], PrimaryBindings.Filter(catalog, "ship yawleft").Select(a => a.Name));
        Assert.Equal(catalog.Count, PrimaryBindings.Filter(catalog, "  ").Count);
    }

    [Fact]
    public void ToSave_NullForTheDefaults_ElseInCatalogOrder()
    {
        Assert.Null(PrimaryBindings.ToSave(Names, [.. PrimaryBindings.Defaults(Names).Reverse()]));
        Assert.Equal(["YawAxisRaw", "UseBoostJuice", "Gone"], PrimaryBindings.ToSave(Names, ["Gone", "UseBoostJuice", "YawAxisRaw"]));
        Assert.Equal([], PrimaryBindings.ToSave(Names, [])!);
    }

    [Fact]
    public void NoPrimaryList_NoGroups()
    {
        ControlNames bare = ControlNames.Parse("""{ "version": 1, "tabs": [ { "id": "ship", "name": "Ship", "preset": 1, "sections": [] } ], "controls": {} }""");

        Assert.Empty(PrimaryBindings.Build(bare, ControlTree.Build(bare, this.bindings, this.schemes, DeviceNames.None)));
    }
}
