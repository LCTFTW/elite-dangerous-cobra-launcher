namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="GraphicsNames"/>: the shipped table and made-up ones.</summary>
public sealed class GraphicsNamesTests
{
    private static GraphicsNames Shipped => GraphicsNames.Load(Path.Combine(AppContext.BaseDirectory, GraphicsNames.FileName));

    [Fact]
    public void ShippedTable_LoadsWithoutProblems()
    {
        GraphicsNames names = Shipped;

        Assert.Null(names.Problem);
        Assert.Equal(["Display", "Preset", "Quality", "Camera and view", "VR and 3D", "Other"], names.Sections.Select(s => s.Name));
        Assert.Equal("Window mode", names.For("display:FullScreen")!.Name);
        Assert.Equal("Borderless", names.For("display:FullScreen")!.Values["2"]);
        Assert.True(names.For("quality:DOFEnabled")!.Flag);
        Assert.Null(names.For("display:NotASetting"));
    }

    [Fact]
    public void ShippedTable_EverySectionHasSettings_KeyRowsNameKnownSettings()
    {
        GraphicsNames names = Shipped;

        Assert.All(names.Sections, section => Assert.Contains(names.Settings, s => s.Section == section.Id));
        Assert.InRange(names.Key.Count, 8, 12);
        Assert.All(names.Key.SelectMany(k => k.Settings), id => Assert.NotNull(names.For(id)));
        Assert.Equal("Resolution", names.Key[0].Name);
        Assert.Contains(names.Key, k => k.Compute == "hud");
    }

    [Fact]
    public void ShippedTable_NamesEveryElementOfTheKnownFiles()
    {
        // Every element seen in the owner's files (Odyssey 4.5) and the built-in High preset has a name.
        string[] seen =
        [
            "display:ScreenWidth", "display:ScreenHeight", "display:VSync", "display:FullScreen", "display:PresentInterval", "display:Adapter",
            "display:Monitor", "display:DX11_RefreshRateNumerator", "display:DX11_RefreshRateDenominator", "display:LimitFrameRate", "display:MaxFramesPerSecond",
            "settings:Version", "settings:PresetName", "settings:StereoscopicMode", "settings:IPDAmount", "settings:AMDCrashFix", "settings:FOV",
            "settings:HumanoidFOV", "settings:HighResScreenCapAntiAlias", "settings:HighResScreenCapScale", "settings:GammaOffset", "settings:DisableGuiEffects",
            "settings:StereoFocalDistance", "settings:StencilDump", "settings:ShaderWarming", "settings:VehicleMotionBlackout",
            "settings:VehicleMaintainHorizonCamera", "settings:DisableCameraShake", "settings:HeadBobScale", "settings:TerrainCheckerboardRenderingEnabled",
            "quality:BlurEnabled", "quality:TerrainCheckerboardRenderingEnabled", "quality:DirectionalShadowQuality", "quality:SpotShadowQuality",
            "quality:UpscalingQuality", "quality:TextureQualityEx", "quality:AAMode", "quality:TextureFilterQuality", "quality:SurfaceSamplerQuality",
            "quality:PerformanceQualitySetting", "quality:ResolutionSetting", "quality:AOQuality", "quality:DOFEnabled", "quality:BloomQuality",
            "quality:EnvmapQuality", "quality:MaterialQuality", "quality:EnvironmentQuality", "quality:FXQuality", "quality:ParticleEffectsQuality",
            "quality:GalaxyMapQuality", "quality:GUIColourQuality", "quality:TerrainQuality", "quality:TerrainLodBlendingQuality",
            "quality:SurfaceMaterialQuality", "quality:JetConeQuality", "quality:VolumetricsQuality", "quality:LODDistanceScale",
            "quality:HMDRenderTargetMultiplier", "quality:SSAAMultiplier", "quality:GpuSchedulerMultiplier", "quality:FFXCASIntensity",
            "quality:FOV", "quality:TextureQuality",
        ];

        Assert.All(seen, id => Assert.NotNull(Shipped.For(id)));
    }

    [Fact]
    public void Parse_ReadsSectionsSettingsAndKey()
    {
        GraphicsNames names = GraphicsNames.Parse("""
            {
              "version": 1,
              "sections": [ { "id": "display", "name": "Display" }, { "id": "other", "name": "Other" } ],
              "settings": [
                { "id": "display:FullScreen", "name": "Window mode", "section": "display", "values": { " 0 ": "Windowed", "1": "" } },
                { "id": "settings:Flagged", "name": "A flag", "section": "other", "flag": true }
              ],
              "key": [
                { "name": "Window mode", "settings": ["display:FullScreen"] },
                { "name": "HUD", "settings": [], "compute": "hud" },
                { "name": "Both", "settings": ["display:FullScreen", "settings:Flagged"], "format": "{0}/{1}" }
              ]
            }
            """);

        Assert.Null(names.Problem);
        Assert.Equal(["display", "other"], names.Sections.Select(s => s.Id));
        GraphicsSettingInfo mode = names.For("display:FullScreen")!;
        Assert.Equal("display", mode.Section);
        Assert.Equal(new Dictionary<string, string> { ["0"] = "Windowed" }, mode.Values);
        Assert.False(mode.Flag);
        Assert.True(names.For("settings:Flagged")!.Flag);
        Assert.Equal(["Window mode", "HUD", "Both"], names.Key.Select(k => k.Name));
        Assert.Equal("hud", names.Key[1].Compute);
        Assert.Equal("{0}/{1}", names.Key[2].Format);
        Assert.Null(names.Key[0].Format);
    }

    [Fact]
    public void Parse_SkipsBadEntries_AndCountsThem()
    {
        GraphicsNames names = GraphicsNames.Parse("""
            {
              "version": 1,
              "sections": [ { "id": "display", "name": "Display" }, { "id": "display", "name": "Twice" }, { "id": "", "name": "No id" } ],
              "settings": [
                { "id": "display:Good", "name": "Good", "section": "display" },
                { "id": "display:Good", "name": "Twice", "section": "display" },
                { "id": "nofile:X", "name": "Unknown file", "section": "display" },
                { "id": "display:", "name": "No element", "section": "display" },
                { "id": "display:A:B", "name": "Two colons", "section": "display" },
                { "id": "display:NoName", "section": "display" },
                { "id": "display:NoSection", "name": "No section", "section": "missing" }
              ],
              "key": [
                { "name": "Good", "settings": ["display:Good"] },
                { "settings": ["display:Good"] },
                { "name": "Bad id", "settings": ["nope"] },
                { "name": "Unknown compute", "settings": ["display:Good"], "compute": "magic" },
                { "name": "Empty", "settings": [] }
              ]
            }
            """);

        Assert.Equal(["Display"], names.Sections.Select(s => s.Name));
        Assert.Equal(["display:Good"], names.Settings.Select(s => s.Id));
        Assert.Equal(["Good"], names.Key.Select(k => k.Name));
        Assert.Equal("graphics.json: 12 entries skipped (missing names, bad ids, or unknown sections).", names.Problem);
    }

    [Theory]
    [InlineData("{ broken", "graphics.json is broken")]
    [InlineData("null", "graphics.json is empty.")]
    [InlineData("""{ "version": 2 }""", "graphics.json is made for a newer launcher (format 2).")]
    public void Parse_BadFile_EmptyTableWithProblem(string text, string problem)
    {
        GraphicsNames names = GraphicsNames.Parse(text);

        Assert.StartsWith(problem, names.Problem);
        Assert.Empty(names.Sections);
        Assert.Empty(names.Settings);
        Assert.Empty(names.Key);
    }

    [Fact]
    public void Load_MissingFile_EmptyTableWithProblem()
    {
        using var temp = new TempFolder();

        GraphicsNames names = GraphicsNames.Load(temp.File(GraphicsNames.FileName));

        Assert.Equal("graphics.json is missing, so settings show their game names.", names.Problem);
        Assert.Empty(names.Settings);
    }
}
