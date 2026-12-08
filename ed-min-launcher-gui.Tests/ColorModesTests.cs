namespace ed_min_launcher_gui.Tests;

public sealed class ColorModesTests
{
    [Theory]
    [InlineData("system", "system", SystemColorMode.System)]
    [InlineData("light", "light", SystemColorMode.Classic)]
    [InlineData("dark", "dark", SystemColorMode.Dark)]
    [InlineData("DARK", "dark", SystemColorMode.Dark)]
    [InlineData(" Light ", "light", SystemColorMode.Classic)]
    [InlineData("", "system", SystemColorMode.System)]
    [InlineData("classic", "system", SystemColorMode.System)]
    [InlineData("purple", "system", SystemColorMode.System)]
    [InlineData(null, "system", SystemColorMode.System)]
    public void ParseAndNormalize(string? value, string normalized, SystemColorMode mode)
    {
        Assert.Equal(normalized, ColorModes.Normalize(value));
        Assert.Equal(mode, ColorModes.Parse(value));
    }

    [Fact]
    public void All_MatchesComboOrder()
    {
        Assert.Equal(["system", "light", "dark"], ColorModes.All);
    }
}
