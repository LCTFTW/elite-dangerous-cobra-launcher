namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="GraphicsSettings"/> over made-up graphics folders and game folders in temp folders.</summary>
public sealed class GraphicsSettingsTests : IDisposable
{
    private const string Display = """
        <?xml version="1.0" encoding="UTF-8" ?>
        <DisplayConfig>
        	<ScreenWidth>2560</ScreenWidth>
        	<ScreenHeight>1440</ScreenHeight>
        	<VSync>false</VSync>
        	<FullScreen>2</FullScreen>
        	<Monitor>1</Monitor>
        	<DX11_RefreshRateNumerator>239999</DX11_RefreshRateNumerator>
        	<DX11_RefreshRateDenominator>1000</DX11_RefreshRateDenominator>
        	<LimitFrameRate>true</LimitFrameRate>
        	<MaxFramesPerSecond>144</MaxFramesPerSecond>
        	<NewDisplayThing>7</NewDisplayThing>
        </DisplayConfig>
        """;

    private readonly TempFolder temp = new();

    private readonly GraphicsNames names = GraphicsNames.Parse("""
        {
          "version": 1,
          "sections": [ { "id": "display", "name": "Display" }, { "id": "preset", "name": "Preset" }, { "id": "quality", "name": "Quality" },
                        { "id": "camera", "name": "Camera" }, { "id": "other", "name": "Other" } ],
          "settings": [
            { "id": "display:ScreenWidth", "name": "Screen width", "section": "display" },
            { "id": "display:ScreenHeight", "name": "Screen height", "section": "display" },
            { "id": "display:FullScreen", "name": "Window mode", "section": "display", "values": { "0": "Windowed", "1": "Fullscreen", "2": "Borderless" } },
            { "id": "display:Monitor", "name": "Monitor", "section": "display" },
            { "id": "display:VSync", "name": "VSync", "section": "display" },
            { "id": "display:LimitFrameRate", "name": "Limit frame rate", "section": "display" },
            { "id": "display:MaxFramesPerSecond", "name": "Frame rate limit", "section": "display" },
            { "id": "display:DX11_RefreshRateNumerator", "name": "Refresh numerator", "section": "display" },
            { "id": "display:DX11_RefreshRateDenominator", "name": "Refresh denominator", "section": "display" },
            { "id": "settings:PresetName", "name": "Quality preset", "section": "preset" },
            { "id": "quality:SSAAMultiplier", "name": "Supersampling", "section": "quality" },
            { "id": "quality:DOFEnabled", "name": "Depth of field", "section": "quality", "flag": true },
            { "id": "settings:FOV", "name": "Field of view", "section": "camera" }
          ],
          "key": [
            { "name": "Resolution", "settings": ["display:ScreenWidth", "display:ScreenHeight"], "format": "{0} x {1}" },
            { "name": "Window mode", "settings": ["display:FullScreen"] },
            { "name": "Refresh rate", "settings": ["display:DX11_RefreshRateNumerator", "display:DX11_RefreshRateDenominator"], "compute": "hz" },
            { "name": "Frame rate limit", "settings": ["display:LimitFrameRate", "display:MaxFramesPerSecond"], "compute": "fpscap" },
            { "name": "Supersampling", "settings": ["quality:SSAAMultiplier"] },
            { "name": "Field of view", "settings": ["settings:FOV"] },
            { "name": "Custom HUD colour", "settings": [], "compute": "hud" }
          ]
        }
        """);

    public void Dispose() => this.temp.Dispose();

    private static string SettingsXml(string preset) => $"""
        <?xml version="1.0" encoding="UTF-8" ?>
        <GraphicsOptions>
        	<Version>1</Version>
        	<PresetName>{preset}</PresetName>
        	<FOV>60.000000</FOV>
        </GraphicsOptions>
        """;

    private static string Fxcfg(string root, string ssaa) => $"""
        <?xml version="1.0" encoding="UTF-8" ?>
        <{root} PresetName="X">
        	<SSAAMultiplier>{ssaa}</SSAAMultiplier>
        	<DOFEnabled>1</DOFEnabled>
        </{root}>
        """;

    private string Set(string preset, params (string Name, string Text)[] more)
    {
        string set = this.temp.Dir("set");
        File.WriteAllText(Path.Combine(set, GraphicsSettings.DisplayFile), Display);
        File.WriteAllText(Path.Combine(set, GraphicsSettings.SettingsFile), SettingsXml(preset));
        foreach ((string name, string text) in more)
        {
            File.WriteAllText(Path.Combine(set, name), text);
        }

        return set;
    }

    private string GameWithPreset(string preset, string ssaa)
    {
        string defaults = this.temp.Dir(@"Game\Products\elite-dangerous-odyssey-64\OptionDefaults");
        File.WriteAllText(Path.Combine(defaults, preset + ".fxcfg"), Fxcfg("RenderOptions", ssaa));
        return this.temp.File("Game");
    }

    private static GraphicsSection Section(GraphicsView view, string name) => Assert.Single(view.Sections, s => s.Name == name);

    [Fact]
    public void Custom_NewestCustomFileByVersionNumber_SectionsInTableOrder()
    {
        string set = Set("Custom", ("Custom.4.9.fxcfg", Fxcfg("Root", "0.5")), ("Custom.4.10.fxcfg", Fxcfg("Root", "1.250000")), ("Custom.3.0.fxcfg", Fxcfg("Root", "2")));

        GraphicsView view = GraphicsSettings.Read(this.names, set, null);

        Assert.Null(view.Problem);
        Assert.Equal("Custom", view.PresetName);
        Assert.Equal("Custom preset (Custom.4.10.fxcfg)", view.QualitySource);
        Assert.Equal(["Display", "Preset", "Quality", "Camera", "Other"], view.Sections.Select(s => s.Name));
        Assert.Equal(
            [("Supersampling", "1.25", "Custom.4.10.fxcfg"), ("Depth of field", "Yes", "Custom.4.10.fxcfg")],
            Section(view, "Quality").Rows.Select(r => (r.Name, r.Value, r.File)));
        Assert.Equal(("display:FullScreen", "Window mode", "Borderless", "DisplaySettings.xml"),
            Section(view, "Display").Rows.Where(r => r.Name == "Window mode").Select(r => (r.Id, r.Name, r.Value, r.File)).Single());
        Assert.Equal("60", Section(view, "Camera").Rows.Single().Value);
    }

    [Fact]
    public void UnknownElements_UnderOther_WithTheOverridesAndStartRows()
    {
        string set = Set("Custom", ("Custom.4.5.fxcfg", Fxcfg("Root", "1")), (GraphicsSettings.StartFile, "High\r\n"),
            (GraphicsSettings.OverridesFile, "<GraphicsConfig>\n  <GUIColour>\n  </GUIColour>\n</GraphicsConfig>\n"));

        GraphicsView view = GraphicsSettings.Read(this.names, set, null);

        Assert.Equal(
            [("display:NewDisplayThing", "NewDisplayThing", "7"), ("settings:Version", "Version", "1"), (GraphicsSettings.OverridesId, "Overrides file", "yes (4 lines)"),
             (GraphicsSettings.StartId, "Start preset", "High")],
            Section(view, "Other").Rows.Select(r => (r.Id, r.Name, r.Value)));
        Assert.True(view.CustomHud);
    }

    [Fact]
    public void BuiltInPreset_FromTheGameFolder()
    {
        string set = Set("High");

        GraphicsView view = GraphicsSettings.Read(this.names, set, GameWithPreset("High", "0.67"));

        Assert.Null(view.Problem);
        Assert.Equal("Built-in preset High (game folder)", view.QualitySource);
        Assert.Equal(["0.67", "Yes"], Section(view, "Quality").Rows.Select(r => r.Value));
        Assert.Equal("High.fxcfg", Section(view, "Quality").Rows[0].File);
    }

    [Theory]
    [InlineData("High", false, "The game folder isn't set, so the built-in preset High can't be read.")]
    [InlineData("Ultra", true, "The game has no built-in preset Ultra (OptionDefaults\\Ultra.fxcfg).")]
    [InlineData("Custom", true, "The preset is Custom, but there is no Custom.*.fxcfg file.")]
    [InlineData("..\\..\\x", true, "The preset name \"..\\..\\x\" isn't a file name, so its quality values can't be found.")]
    [InlineData("", true, "Settings.xml names no preset, so the quality values can't be found.")]
    public void QualityProblem_ShowsOnTheQualitySection_RestStillShows(string preset, bool withGame, string problem)
    {
        string set = Set(preset);

        GraphicsView view = GraphicsSettings.Read(this.names, set, withGame ? GameWithPreset("High", "1") : null);

        GraphicsSection quality = Section(view, "Quality");
        Assert.Equal(problem, quality.Problem);
        Assert.Empty(quality.Rows);
        Assert.Null(view.QualitySource);
        Assert.NotEmpty(Section(view, "Display").Rows);
        Assert.Null(view.Problem);
    }

    [Fact]
    public void GameWithoutOptionDefaults_SaysSo()
    {
        string set = Set("High");
        this.temp.Dir(@"Game\Products\elite-dangerous-odyssey-64");

        GraphicsView view = GraphicsSettings.Read(this.names, set, this.temp.File("Game"));

        Assert.Equal("The game's OptionDefaults folder wasn't found, so the built-in preset High can't be read.", Section(view, "Quality").Problem);
    }

    [Fact]
    public void MissingAndBrokenFiles_AreProblems_NotExceptions()
    {
        string set = this.temp.Dir("set");
        File.WriteAllText(Path.Combine(set, GraphicsSettings.DisplayFile), "<DisplayConfig><ScreenWidth>1");

        GraphicsView view = GraphicsSettings.Read(this.names, set, null);

        Assert.StartsWith("DisplaySettings.xml couldn't be read: ", view.Problem);
        Assert.Contains("Settings.xml is missing.", view.Problem);
        Assert.Equal("No Settings.xml, so the quality preset isn't known.", Section(view, "Quality").Problem);
        Assert.Equal([(GraphicsSettings.OverridesId, "no")], Section(view, "Other").Rows.Select(r => (r.Id, r.Value)));
        Assert.False(view.CustomHud);
    }

    [Fact]
    public void OverridesRow_OneLine()
    {
        string set = Set("Custom", (GraphicsSettings.OverridesFile, "<GraphicsConfig/>"));

        GraphicsView view = GraphicsSettings.Read(this.names, set, null);

        Assert.Equal("yes (1 line)", Section(view, "Other").Rows.Single(r => r.Id == GraphicsSettings.OverridesId).Value);
    }

    [Fact]
    public void MissingFolder_Problem()
    {
        GraphicsView view = GraphicsSettings.Read(this.names, this.temp.File("nope"), null);

        Assert.EndsWith("nope doesn't exist.", view.Problem);
        Assert.Empty(view.Sections);
    }

    [Fact]
    public void Key_FormatsComputesAndNotSet()
    {
        string set = Set("Ultra", (GraphicsSettings.OverridesFile, "<GraphicsConfig/>"));

        IReadOnlyList<KeyRow> key = GraphicsSettings.Key(this.names, GraphicsSettings.Read(this.names, set, null));

        Assert.Equal(
        [
            new KeyRow("Resolution", "2560 x 1440", true, "display:ScreenWidth"),
            new KeyRow("Window mode", "Borderless", true, "display:FullScreen"),
            new KeyRow("Refresh rate", "240 Hz", true, "display:DX11_RefreshRateNumerator"),
            new KeyRow("Frame rate limit", "144 fps", true, "display:LimitFrameRate"),
            new KeyRow("Supersampling", "not set", false, "quality:SSAAMultiplier"),
            new KeyRow("Field of view", "60", true, "settings:FOV"),
            new KeyRow("Custom HUD colour", "No", true, GraphicsSettings.OverridesId),
        ], key);
    }

    [Fact]
    public void Key_FrameRateOff_AndOneOfTwoMissing()
    {
        string set = this.temp.Dir("set");
        File.WriteAllText(Path.Combine(set, GraphicsSettings.DisplayFile), """
            <DisplayConfig><ScreenHeight>720</ScreenHeight><LimitFrameRate>false</LimitFrameRate><MaxFramesPerSecond>60</MaxFramesPerSecond>
            <DX11_RefreshRateNumerator>60</DX11_RefreshRateNumerator><DX11_RefreshRateDenominator>0</DX11_RefreshRateDenominator></DisplayConfig>
            """);

        IReadOnlyList<KeyRow> key = GraphicsSettings.Key(this.names, GraphicsSettings.Read(this.names, set, null));

        Assert.Equal(new KeyRow("Resolution", "? x 720", true, "display:ScreenHeight"), key[0]);
        Assert.Equal("60 / 0", key[2].Value);
        Assert.Equal("off", key[3].Value);
    }

    [Theory]
    [InlineData("60.000000", "60")]
    [InlineData("0.001000", "0.001")]
    [InlineData("-1.50", "-1.5")]
    [InlineData("true", "Yes")]
    [InlineData("False", "No")]
    [InlineData("1", "1")]
    [InlineData("  ", "(empty)")]
    [InlineData("1.2.3", "1.2.3")]
    public void Format_WithoutATableEntry(string raw, string shown) => Assert.Equal(shown, GraphicsSettings.Format(null, raw));

    [Fact]
    public void Format_LabelsAndFlags()
    {
        var flag = new GraphicsSettingInfo("quality:DOFEnabled", "DOF", "quality", new Dictionary<string, string>(), true);
        var mode = new GraphicsSettingInfo("display:FullScreen", "Mode", "display", new Dictionary<string, string> { ["2"] = "Borderless" }, false);

        Assert.Equal("Yes", GraphicsSettings.Format(flag, "1"));
        Assert.Equal("No", GraphicsSettings.Format(flag, "0"));
        Assert.Equal("2", GraphicsSettings.Format(flag, "2"));
        Assert.Equal("Borderless", GraphicsSettings.Format(mode, " 2 "));
        Assert.Equal("3", GraphicsSettings.Format(mode, "3"));
    }

    [Fact]
    public void KeyStatus_PresetSourceThenProblems()
    {
        var custom = new GraphicsView("Custom", "Custom preset (Custom.4.5.fxcfg)", null, []);
        var builtIn = new GraphicsView("High", null, "Settings.xml is missing.", [new GraphicsSection("Quality", "The game folder isn't set.", [])]);
        var nothing = new GraphicsView(null, null, null, []);

        Assert.Equal("Set A: Custom preset (Custom.4.5.fxcfg).", OptionSetsPage.KeyStatus("A", custom, null));
        Assert.Equal("Set A: preset High. Double-click a setting to see it in the viewer. Settings.xml is missing. The game folder isn't set. graphics.json is missing.",
            OptionSetsPage.KeyStatus("A", builtIn, "graphics.json is missing."));
        Assert.Equal("Set A.", OptionSetsPage.KeyStatus("A", nothing, null));
    }

    [Fact]
    public void Filter_EveryWord_InNameValueElementOrSection()
    {
        GraphicsSection display = new("Display", null, [new("display:FullScreen", "Window mode", "Borderless", "DisplaySettings.xml"), new("display:VSync", "VSync", "No", "DisplaySettings.xml")]);
        GraphicsSection quality = new("Quality", "No preset.", []);
        GraphicsSection camera = new("Camera", null, [new("settings:FOV", "Field of view", "60", "Settings.xml")]);
        GraphicsSection[] all = [display, quality, camera];

        Assert.Same(all, GraphicsSettings.Filter(all, "  "));
        Assert.Equal(["Window mode"], GraphicsSettings.Filter(all, "border WINDOW").SelectMany(s => s.Rows).Select(r => r.Name));
        Assert.Equal(["Window mode", "VSync"], GraphicsSettings.Filter(all, "display").SelectMany(s => s.Rows).Select(r => r.Name));
        Assert.Equal(["Field of view"], GraphicsSettings.Filter(all, "fov").SelectMany(s => s.Rows).Select(r => r.Name));
        Assert.Empty(GraphicsSettings.Filter(all, "preset"));
        Assert.Empty(GraphicsSettings.Filter(all, "window 60"));
    }

    [Fact]
    public void ShippedTable_ReadsAFolderLikeTheOwners()
    {
        string set = Set("Custom", ("Custom.4.5.fxcfg", Fxcfg("Root", "1.000000")));

        GraphicsView view = GraphicsSettings.Read(GraphicsNames.Real, set, null);
        IReadOnlyList<KeyRow> key = GraphicsSettings.Key(GraphicsNames.Real, view);

        Assert.Equal("2560 x 1440", key.Single(k => k.Name == "Resolution").Value);
        Assert.Equal("Borderless", key.Single(k => k.Name == "Window mode").Value);
        Assert.Equal("1", key.Single(k => k.Name == "Supersampling").Value);
        Assert.Equal("Settings file version", view.Sections.Single(s => s.Name == "Other").Rows.Single(r => r.Id == "settings:Version").Name);
    }

    [Fact]
    public void CustomHud_CommentedOutColour_IsNo()
    {
        string commented = Set("Custom", (GraphicsSettings.OverridesFile, "<GraphicsConfig><!-- <GUIColour><Default/></GUIColour> --></GraphicsConfig>"));
        Assert.False(GraphicsSettings.Read(this.names, commented, null).CustomHud);

        string real = Set("Custom", (GraphicsSettings.OverridesFile, "<GraphicsConfig><GUIColour><Default/></GUIColour></GraphicsConfig>"));
        Assert.True(GraphicsSettings.Read(this.names, real, null).CustomHud);
    }

    [Fact]
    public void BrokenSettingsXml_SaysItCouldNotBeRead()
    {
        string set = this.temp.Dir("broken");
        File.WriteAllText(Path.Combine(set, GraphicsSettings.SettingsFile), "<GraphicsOptions><PresetName>Hi");

        GraphicsView view = GraphicsSettings.Read(this.names, set, null);

        Assert.Equal("Settings.xml couldn't be read, so the quality preset isn't known.", Section(view, "Quality").Problem);
    }

    [Fact]
    public void Key_FrameRate_OnlyMaximum_AndTrimmedNumber()
    {
        string only = this.temp.Dir("only");
        File.WriteAllText(Path.Combine(only, GraphicsSettings.DisplayFile), "<DisplayConfig><MaxFramesPerSecond>60.000000</MaxFramesPerSecond></DisplayConfig>");
        string on = this.temp.Dir("on");
        File.WriteAllText(Path.Combine(on, GraphicsSettings.DisplayFile),
            "<DisplayConfig><LimitFrameRate>true</LimitFrameRate><MaxFramesPerSecond>60.000000</MaxFramesPerSecond></DisplayConfig>");

        Assert.Equal("?", GraphicsSettings.Key(this.names, GraphicsSettings.Read(this.names, only, null))[3].Value);
        Assert.Equal("60 fps", GraphicsSettings.Key(this.names, GraphicsSettings.Read(this.names, on, null))[3].Value);
    }

    [Fact]
    public void Filter_IgnoresTheFilePartOfTheId()
    {
        GraphicsSection camera = new("Camera", null, [new("settings:FOV", "Field of view", "60", "Settings.xml"), new("settings:Version", "Settings file version", "3", "Settings.xml")]);

        Assert.Equal(["Settings file version"], GraphicsSettings.Filter([camera], "settings").SelectMany(s => s.Rows).Select(r => r.Name));
    }

    [Fact]
    public void EmptyStartPreset_ShowsEmpty()
    {
        string set = Set("Custom", (GraphicsSettings.StartFile, ""));

        Assert.Equal("(empty)", Section(GraphicsSettings.Read(this.names, set, null), "Other").Rows.Single(r => r.Id == GraphicsSettings.StartId).Value);
    }
}
