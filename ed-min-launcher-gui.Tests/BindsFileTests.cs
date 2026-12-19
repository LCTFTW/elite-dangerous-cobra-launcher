using System.Text;

namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="BindsFile"/>, <see cref="StartPreset"/> and <see cref="PresetFiles"/> on made-up files in temp folders.</summary>
public sealed class BindsFileTests : IDisposable
{
    private const string Sample = """
        <?xml version="1.0" encoding="UTF-8" ?>
        <Root PresetName="Custom" MajorVersion="4" MinorVersion="2">
        	<KeyboardLayout>en-US</KeyboardLayout>
        	<MouseSensitivity Value="1.00000000" />
        	<YawAxisRaw>
        		<Binding Device="28DE11FF" Key="GamePad_RStickX" />
        		<Inverted Value="1" />
        		<Deadzone Value="0.00000000" />
        	</YawAxisRaw>
        	<YawLeftButton>
        		<Primary Device="Keyboard" Key="Key_A" />
        		<Secondary Device="{NoDevice}" Key="" />
        	</YawLeftButton>
        	<SetSpeedZero>
        		<Primary Device="Keyboard" Key="Key_X" />
        		<Secondary Device="28DE11FF" Key="GamePad_RBumper">
        			<Modifier Device="28DE11FF" Key="GamePad_LBumper" />
        			<Modifier Device="Keyboard" Key="Key_LeftShift" />
        		</Secondary>
        	</SetSpeedZero>
        	<RollLeftButton>
        		<Primary Device="{NoDevice}" Key="" />
        		<Secondary Device="{NoDevice}" Key="" />
        	</RollLeftButton>
        	<BlockMouseDecay>
        		<Primary Device="{NoDevice}" Key="" />
        		<Secondary Device="{NoDevice}" Key="" />
        		<ToggleOn Value="0" />
        	</BlockMouseDecay>
        </Root>
        """;

    private readonly TempFolder temp = new();

    public void Dispose() => this.temp.Dispose();

    private static BindsFile parse(string text) => BindsFile.Parse(new MemoryStream(Encoding.UTF8.GetBytes(text)));

    [Fact]
    public void Parse_ReadsThePresetAndTheControlsInOrder_SkippingSettings()
    {
        BindsFile file = parse(Sample);

        Assert.Equal("Custom", file.PresetName);
        Assert.Equal("4.2", file.Version);
        Assert.Equal(["YawAxisRaw", "YawLeftButton", "SetSpeedZero", "RollLeftButton", "BlockMouseDecay"], file.Controls.Select(c => c.Name));
    }

    [Fact]
    public void Parse_Axis_WithInverted()
    {
        BoundControl yaw = parse(Sample).Controls[0];

        Assert.Equal(new AxisBinding(new InputKey("28DE11FF", "GamePad_RStickX"), Inverted: true), yaw.Axis);
        Assert.Null(yaw.Primary);
        Assert.True(yaw.IsBound);
    }

    [Fact]
    public void Parse_Buttons_NoDeviceIsUnbound()
    {
        BoundControl yawLeft = parse(Sample).Controls[1];

        Assert.Equal(new InputKey("Keyboard", "Key_A"), yawLeft.Primary!.Input);
        Assert.Empty(yawLeft.Primary.Modifiers);
        Assert.Null(yawLeft.Secondary);
        Assert.Null(yawLeft.Axis);
    }

    [Fact]
    public void Parse_Modifiers_AllKept()
    {
        Binding secondary = parse(Sample).Controls[2].Secondary!;

        Assert.Equal(new InputKey("28DE11FF", "GamePad_RBumper"), secondary.Input);
        Assert.Equal([new InputKey("28DE11FF", "GamePad_LBumper"), new InputKey("Keyboard", "Key_LeftShift")], secondary.Modifiers);
    }

    [Fact]
    public void Parse_UnboundControl_IsListedButNotBound()
    {
        BoundControl roll = parse(Sample).Controls[3];

        Assert.False(roll.IsBound);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not xml")]
    [InlineData("<Other />")]
    [InlineData("<!DOCTYPE Root [<!ENTITY x \"y\">]><Root>&x;</Root>")]
    public void Parse_NotABindingsFile_Throws(string text) =>
        Assert.Throws<InvalidDataException>(() => parse(text));

    [Fact]
    public void Load_ReadsAFileAnotherProgramHasOpen()
    {
        this.temp.Write("Custom.4.2.binds", Sample);
        using var open = new FileStream(this.temp.File("Custom.4.2.binds"), FileMode.Open, FileAccess.ReadWrite, FileShare.ReadWrite);

        Assert.Equal(5, BindsFile.Load(this.temp.File("Custom.4.2.binds")).Controls.Count);
    }

    [Fact]
    public void StartPreset_FourLines()
    {
        this.temp.Write("StartPreset.4.start", "ConsoleX360\r\nCustom\r\nConsoleX360\r\nConsoleX360\r\n");

        Assert.Equal(["ConsoleX360", "Custom", "ConsoleX360", "ConsoleX360"], StartPreset.Load(this.temp.Path));
    }

    [Fact]
    public void StartPreset_OneLine_IsEverySection() =>
        Assert.Equal(["Custom", "Custom", "Custom", "Custom"], StartPreset.Parse("Custom\n"));

    [Fact]
    public void StartPreset_ShortFile_RestNotSet() =>
        Assert.Equal(["A", "B", null, null], StartPreset.Parse("A\nB\n\n"));

    [Fact]
    public void StartPreset_NoFile_NoneSet() =>
        Assert.Equal(new string?[4], StartPreset.Load(this.temp.Path));

    [Fact]
    public void PresetFiles_TheHighestVersionInTheBindingsFolder_BackupsIgnored()
    {
        string bindings = this.temp.Dir("Bindings");
        foreach (string name in new[] { "Custom.4.1.binds", "Custom.4.2.binds", "Custom.4.10.binds.123.backup", "Custom2.4.9.binds" })
        {
            File.WriteAllText(Path.Combine(bindings, name), Sample);
        }

        Assert.Equal(new PresetFile(Path.Combine(bindings, "Custom.4.2.binds"), BuiltIn: false), PresetFiles.Find("custom", bindings, null));
    }

    [Fact]
    public void PresetFiles_BuiltInFromTheGameFolder()
    {
        string bindings = this.temp.Dir("Bindings");
        string schemes = this.temp.Dir("ControlSchemes");
        File.WriteAllText(Path.Combine(schemes, "ConsoleX360.binds"), Sample);

        Assert.Equal(new PresetFile(Path.Combine(schemes, "ConsoleX360.binds"), BuiltIn: true), PresetFiles.Find("ConsoleX360", bindings, schemes));
        Assert.Null(PresetFiles.Find("Missing", bindings, schemes));
        Assert.Null(PresetFiles.Find("ConsoleX360", bindings, null));
    }

    [Fact]
    public void ControlSchemes_TheOdysseyClientFirst_ThenHorizons()
    {
        string game = this.temp.Dir("Game");
        string horizons = this.temp.Dir(@"Game\Products\elite-dangerous-64\ControlSchemes");
        File.WriteAllText(Path.Combine(game, "Products", "elite-dangerous-64", "EliteDangerous64.exe"), "");

        Assert.Equal(horizons, PresetFiles.ControlSchemesFor(game));

        string odyssey = this.temp.Dir(@"Game\Products\elite-dangerous-odyssey-64\ControlSchemes");
        File.WriteAllText(Path.Combine(game, "Products", "elite-dangerous-odyssey-64", "EliteDangerous64.exe"), "");

        Assert.Equal(odyssey, PresetFiles.ControlSchemesFor(game));
        Assert.Null(PresetFiles.ControlSchemesFor(null));
        Assert.Null(PresetFiles.ControlSchemesFor(this.temp.Dir("Empty")));
    }

    [Theory]
    [InlineData("")]
    [InlineData("..\\x")]
    [InlineData("a/b")]
    public void PresetFiles_OddNames_FindNothing(string preset) =>
        Assert.Null(PresetFiles.Find(preset, this.temp.Path, this.temp.Path));

    [Fact]
    public void PresetFiles_Used_CustomFirst_EachOnce_MissingLeftOut()
    {
        string bindings = this.temp.Dir("Bindings");
        string schemes = this.temp.Dir("ControlSchemes");
        File.WriteAllText(Path.Combine(bindings, "StartPreset.4.start"), "ConsoleX360\r\nCustom\r\nMissing\r\nConsoleX360\r\n");
        File.WriteAllText(Path.Combine(bindings, "Custom.4.2.binds"), Sample);
        File.WriteAllText(Path.Combine(schemes, "ConsoleX360.binds"), Sample);

        Assert.Equal(
            [new PresetFile(Path.Combine(bindings, "Custom.4.2.binds"), BuiltIn: false), new PresetFile(Path.Combine(schemes, "ConsoleX360.binds"), BuiltIn: true)],
            PresetFiles.Used(bindings, schemes));
        Assert.Empty(PresetFiles.Used(this.temp.Dir("Empty"), schemes));
    }

    [Fact]
    public void PresetFiles_VersionTooBig_Skipped()
    {
        string bindings = this.temp.Dir("Bindings");
        File.WriteAllText(Path.Combine(bindings, "Custom.4.2.binds"), Sample);
        File.WriteAllText(Path.Combine(bindings, "Custom.99999999999.0.binds"), Sample);

        Assert.Equal(Path.Combine(bindings, "Custom.4.2.binds"), PresetFiles.Find("Custom", bindings, null)?.Path);
    }

    [Fact]
    public void PresetFiles_Used_StartPresetLocked_None()
    {
        string bindings = this.temp.Dir("Bindings");
        File.WriteAllText(Path.Combine(bindings, "StartPreset.4.start"), "Custom\r\n");
        File.WriteAllText(Path.Combine(bindings, "Custom.4.2.binds"), Sample);
        using var locked = new FileStream(Path.Combine(bindings, "StartPreset.4.start"), FileMode.Open, FileAccess.Read, FileShare.None);

        Assert.Empty(PresetFiles.Used(bindings, null));
        Assert.False(StartPreset.TryLoad(bindings, out _, out string? problem));
        Assert.StartsWith("StartPreset.4.start couldn't be read", problem);
    }
}
