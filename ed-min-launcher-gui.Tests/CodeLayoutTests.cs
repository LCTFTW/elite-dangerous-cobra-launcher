namespace ed_min_launcher_gui.Tests;

/// <summary>Plain in-memory controls: no window handles, nothing shown.</summary>
public sealed class CodeLayoutTests : IDisposable
{
    private readonly TempFolder temp = new();

    public void Dispose() => this.temp.Dispose();

    /// <summary>A font as Windows' display scaling gives it to a page at <paramref name="factor"/>.</summary>
    private static Font scaledFont(float factor) => new(Control.DefaultFont.FontFamily, Control.DefaultFont.Size * factor);

    [Fact]
    public void Factor_IsTheActualOverTheDesignedWidth()
    {
        Assert.Equal(1.5f, CodeLayout.Factor(1200, 800));
        Assert.Equal(150, CodeLayout.Scaled(100, 1.5f));
        Assert.Equal(100, CodeLayout.Unscaled(150, 1.5f));
    }

    [Theory]
    [InlineData(1.0f)]
    [InlineData(1.5f)]
    [InlineData(2.0f)]
    public void PlaceRow_SizesInUnscaledUnits_FromTheGivenFont(float factor)
    {
        using Font font = scaledFont(factor);
        using var narrow = new Button { Text = "OK" };
        using var wide = new Button { Text = "A rather long button text to measure" };

        Button[] row = CodeLayout.PlaceRow(6, 10, font, factor, 90, narrow, wide);

        using var reference = new Button { Text = wide.Text };
        int unscaledText = reference.PreferredSize.Width;   // the default font, which is the 100% font here
        Assert.All(row, b => Assert.False(b.AutoSize));
        Assert.All(row, b => Assert.Equal(CodeLayout.ButtonHeight, b.Height));
        Assert.Equal(new Point(6, 10), narrow.Location);
        Assert.Equal(90, narrow.Width);
        Assert.Equal(narrow.Right + CodeLayout.Gap, wide.Left);
        // Text doesn't widen exactly with the font size (hinting, fixed padding), so within 5%.
        Assert.InRange(wide.Width, unscaledText * 0.95, unscaledText * 1.05);
        Assert.NotSame(font, wide.Font);   // back to the ambient font, which the window zoom then sets

    }

    [Fact]
    public void AlignRight_MovesTheRowSoItEndsThere()
    {
        using var a = new Button();
        using var b = new Button();
        Button[] row = CodeLayout.PlaceRow(6, 0, Control.DefaultFont, 1f, 90, a, b);

        CodeLayout.AlignRight(500, row);

        Assert.Equal(500, b.Right);
        Assert.Equal(b.Left - CodeLayout.Gap, a.Right);
    }

    [Fact]
    public void Overlaps_And_Outside_FindTheBadControls()
    {
        using var panel = new Panel { ClientSize = new Size(200, 100) };
        var first = new Label { Bounds = new Rectangle(0, 0, 50, 20) };
        var second = new Label { Bounds = new Rectangle(40, 10, 50, 20) };
        var apart = new Label { Bounds = new Rectangle(100, 50, 50, 20) };
        var outside = new Label { Bounds = new Rectangle(180, 90, 50, 20) };
        panel.Controls.AddRange([first, second, apart, outside]);

        Assert.Equal([(first, second)], CodeLayout.Overlaps(panel));
        Assert.Equal([outside], CodeLayout.Outside(panel));
    }

    [Theory]
    [InlineData(1.0f, "bindings")]
    [InlineData(1.25f, "bindings")]
    [InlineData(1.5f, "graphics settings")]
    [InlineData(1.75f, "graphics settings")]
    [InlineData(2.0f, "graphics settings")]
    public void OptionSetsPage_HasNoOverlaps_AtAnyDisplayScaling(float factor, string noun)
    {
        // As Windows' display scaling leaves the page before the code adds to it: size and font both scaled.
        using Font font = scaledFont(factor);
        using var page = new TabPage { Font = font };
        page.ClientSize = new Size(CodeLayout.Scaled(797, factor), CodeLayout.Scaled(523, factor));
        bool bindings = noun == "bindings";
        var swap = new OptionsSwap(bindings ? OptionsKind.Bindings : OptionsKind.Graphics, this.temp.Dir("Options"), this.temp.Dir("ours"), () => false);
        var runner = new OptionsSwapRunner(swap, _ => { });

        var sets = new OptionSetsPage(page, runner, new AppStore(this.temp.Dir("data")), _ => { }, noun, "A or B", "Some explanation.");

        Assert.Empty(CodeLayout.Overlaps(page));
        Assert.Empty(CodeLayout.Outside(page));
        // Not grown by AutoSize in the scaled font (that pushed row 1 into row 2). Scale rounds both edges, so +-1.
        int height = CodeLayout.Scaled(CodeLayout.ButtonHeight, factor);
        Assert.All(page.Controls.OfType<Button>(), b => Assert.InRange(b.Height, height - 1, height + 1));

        // v0.12.2/v0.12.3, Graphics v0.13: the right pane, Primary bindings or Key settings first; each tab's controls inside it.
        Assert.Equal([bindings ? "Primary bindings" : "Key settings", "Versions"], sets.Pane!.TabPages.Cast<TabPage>().Select(t => t.Text));
        foreach (TabPage tab in sets.Pane.TabPages)
        {
            Assert.Empty(CodeLayout.Overlaps(tab));
            Assert.Empty(CodeLayout.Outside(tab));
            // Primary bindings' Edit list is a little lower than the other buttons (owner, rc4).
            int expected = tab.Text == "Primary bindings" ? CodeLayout.Scaled(OptionSetsPage.EditListHeight, factor) : height;
            Assert.All(tab.Controls.OfType<Button>(), b => Assert.InRange(b.Height, expected - 1, expected + 1));
        }
    }

    /// <summary>
    /// A stand-in for the General tab at 6x13 designer units, scaled by Windows to the font's <paramref name="charWidth"/> x
    /// <paramref name="charHeight"/>: the GUI and Launcher groups and the bottom rows. Returns the Launcher group's.
    /// </summary>
    private static Panel generalTab(TabPage page, int charWidth, int charHeight)
    {
        var factors = new SizeF(charWidth / 6f, charHeight / 13f);
        page.ClientSize = new Size(CodeLayout.Scaled(797, factors.Width), CodeLayout.Scaled(523, factors.Height));
        Panel[] placeholders = [.. new[] { new Rectangle(3, 6, 788, 100), new Rectangle(3, 112, 788, 137), new Rectangle(3, 491, 788, 30) }
            .Select(designed => new Panel { Bounds = designed })];
        CodeLayout.Scale(factors, placeholders);
        page.Controls.AddRange(placeholders);
        return placeholders[1];
    }

    // What WinForms measured for Segoe UI 9 (the designer's font measures 6x13) at 100% to 300% display scaling: height grows
    // more than width, which put the Steam box on top of the Launcher group from 125% up (v0.13.2, a friend's screenshot).
    [Theory]
    [InlineData(6, 13, 1.0f)]
    [InlineData(7, 15, 1.0f)]
    [InlineData(8, 20, 1.25f)]
    [InlineData(10, 25, 1.5f)]
    [InlineData(12, 30, 1.75f)]
    [InlineData(13, 32, 2.0f)]
    [InlineData(15, 37, 2.25f)]
    [InlineData(17, 41, 2.5f)]
    [InlineData(20, 48, 3.0f)]
    public void GeneralTab_SteamAndUpdatesBoxes_FitUnderTheLauncherGroup_AtAnyDisplayScaling(int charWidth, int charHeight, float scaling)
    {
        using Font font = scaledFont(scaling);
        using var page = new TabPage { Font = font };
        Panel launcher = generalTab(page, charWidth, charHeight);

        var steam = new SteamLaunchGroup(page, launcher, @"C:\Tools\launcher.exe", _ => { });
        var updates = new UpdatesGroup(page, steam.Group, new AppStore(this.temp.Dir("data")), _ => { }, _ => true, () => null, () => { }, enabled: true);

        Assert.True(steam.Group.Top > launcher.Bottom);
        Assert.True(updates.Group.Top > steam.Group.Bottom);
        Assert.Empty(CodeLayout.Overlaps(page));
        Assert.Empty(CodeLayout.Outside(page));
        Assert.Equal(launcher.Width, steam.Group.Width);
        foreach (GroupBox box in new[] { steam.Group, updates.Group })
        {
            Assert.Empty(CodeLayout.Overlaps(box));
            Assert.Empty(CodeLayout.Outside(box));
        }
    }

    [Fact]
    public void SteamLaunchGroup_ShowsTheLaunchOptionForThisExe()
    {
        using var page = new TabPage();
        var group = new SteamLaunchGroup(page, generalTab(page, 6, 13), @"C:\Tools\launcher.exe", _ => { });

        Assert.Contains(group.Group.Controls.OfType<TextBox>(), t => t.Text == @"""C:\Tools\launcher.exe"" %command%");
        Assert.Same(page, group.Group.Parent);
        Assert.Equal(new Rectangle(3, 255, 788, 70), group.Group.Bounds);   // unchanged at 100%
    }
}
