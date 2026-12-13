namespace ed_min_launcher_gui.Tests;

/// <summary>Strings only: nothing here touches the disk.</summary>
public sealed class PathsTests
{
    private const string Nul = "\0";

    [Theory]
    [InlineData(@"C:\Games\Elite", @"c:\games\ELITE")]
    [InlineData(@"C:\Games\Elite\", @"C:\Games\Elite")]
    [InlineData(@"C:\Games\.\Elite", @"C:\Games\Elite")]
    [InlineData(@"C:\Games\x\..\Elite", @"C:\Games\Elite")]
    public void Same_True(string a, string b) => Assert.True(Paths.Same(a, b));

    [Theory]
    [InlineData(@"C:\Games\Elite", @"C:\Games\Elite2")]
    [InlineData(@"C:\Games\Elite", "")]
    [InlineData(@"C:\Games\Elite", @"C:\Games\Eli" + Nul + "te")]
    public void Same_False(string a, string b) => Assert.False(Paths.Same(a, b));

    [Theory]
    [InlineData(@"C:\a\b", @"C:\a", true)]
    [InlineData(@"C:\A\B\c.txt", @"c:\a\", true)]
    [InlineData(@"C:\ab", @"C:\a", false)]
    [InlineData(@"C:\a", @"C:\a", false)]
    [InlineData(@"C:\a\..\b", @"C:\a", false)]
    [InlineData(@"C:\a\b" + Nul, @"C:\a", false)]
    public void IsUnder(string path, string folder, bool expected) => Assert.Equal(expected, Paths.IsUnder(path, folder));

    [Fact]
    public void TryFull_TrimsAndRejectsBlankOrInvalid()
    {
        Assert.Equal(@"C:\Games\Elite", Paths.TryFull(@"  C:\Games\.\Elite "));
        Assert.Null(Paths.TryFull("   "));
        Assert.Null(Paths.TryFull(@"C:\a" + Nul + "b"));
        Assert.True(Path.IsPathFullyQualified(Paths.TryFull("relative")!));
    }
}
