using System.Text.Json;

namespace ed_min_launcher_gui.Tests;

/// <summary>The rules only: no network, no Velopack.</summary>
public sealed class UpdateCheckTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 15, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void IsDue_NeverChecked_OrADayAgo()
    {
        Assert.True(UpdateCheck.IsDue(null, Now));
        Assert.True(UpdateCheck.IsDue(Now.AddHours(-24), Now));
        Assert.True(UpdateCheck.IsDue(Now.AddDays(-30), Now));
        Assert.False(UpdateCheck.IsDue(Now.AddHours(-23), Now));
        Assert.False(UpdateCheck.IsDue(Now, Now));
    }

    [Fact]
    public void IsDue_ALastCheckInTheFuture_IsDue()
    {
        // A clock that was set back: don't wait days for the next check.
        Assert.True(UpdateCheck.IsDue(Now.AddDays(2), Now));
        Assert.False(UpdateCheck.IsDue(Now.AddMinutes(1), Now));
    }

    [Theory]
    [InlineData("v0.9.0", "0.9.1", true)]
    [InlineData("v0.9.0", "v0.10.0", true)]
    [InlineData("0.9.0", "1.0", true)]
    [InlineData("0.9", "0.9.0", false)]
    [InlineData("v0.9.1", "0.9.0", false)]
    [InlineData("0.9.0", "0.9.0", false)]
    [InlineData("0.9.0-rc1", "0.9.0", true)]
    [InlineData("0.9.0", "0.9.0-rc1", false)]
    [InlineData("0.9.0-rc1", "0.9.0-rc2", true)]
    [InlineData("0.9.0+abc", "0.9.0+def", false)]
    [InlineData("", "0.9.1", false)]
    [InlineData("0.9.0", "latest", false)]
    [InlineData("0.9.0", "0.9.0.1", false)]
    [InlineData(null, null, false)]
    public void IsNewer(string? current, string? candidate, bool expected)
    {
        Assert.Equal(expected, UpdateCheck.IsNewer(current, candidate));
    }

    [Fact]
    public void ParseLatestRelease_ReadsTagAndPage()
    {
        (string tag, string page) = UpdateCheck.ParseLatestRelease("""
            { "tag_name": "v0.9.1", "html_url": "https://github.com/LCTFTW/elite-dangerous-cobra-launcher/releases/tag/v0.9.1", "draft": false }
            """);

        Assert.Equal("v0.9.1", tag);
        Assert.Equal("https://github.com/LCTFTW/elite-dangerous-cobra-launcher/releases/tag/v0.9.1", page);
    }

    [Theory]
    [InlineData("""{ "html_url": "https://github.com/LCTFTW/elite-dangerous-cobra-launcher/releases/tag/v1" }""")]
    [InlineData("""{ "tag_name": "v1", "html_url": "https://example.com/releases/tag/v1" }""")]
    [InlineData("""{ "tag_name": "v1" }""")]
    public void ParseLatestRelease_RefusesAnswersWithoutTagOrOurPage(string json)
    {
        Assert.Throws<JsonException>(() => UpdateCheck.ParseLatestRelease(json));
    }

    private static MinEdRelease Release(string tag) =>
        new(Version.Parse(tag.TrimStart('v')), tag, MinEdLauncherInstaller.AllowedDownloadPrefix + tag + "/a_win-x64.zip");

    [Fact]
    public void NewerMinEd_OffersTheNewestCompatible_OnlyWhenNewer()
    {
        MinEdRelease[] releases = [Release("v0.15.0"), Release("v0.14.2"), Release("v0.14.0")];

        Assert.Equal("v0.14.2", UpdateCheck.NewerMinEd("0.14.0", releases)?.Tag);
        Assert.Equal("v0.14.2", UpdateCheck.NewerMinEd("0.13.1", releases)?.Tag);
        Assert.Null(UpdateCheck.NewerMinEd("0.14.2", releases));
        Assert.Null(UpdateCheck.NewerMinEd("0.14.2.0", releases));
        Assert.Null(UpdateCheck.NewerMinEd("0.15.0", releases));
    }

    [Fact]
    public void NewerMinEd_NotInstalledOrUnreadable_IsNull()
    {
        MinEdRelease[] releases = [Release("v0.14.2")];

        Assert.Null(UpdateCheck.NewerMinEd(null, releases));
        Assert.Null(UpdateCheck.NewerMinEd("unknown version", releases));
        Assert.Null(UpdateCheck.NewerMinEd("0.14.0", []));
    }

    [Fact]
    public void Messages_SayWhatWasFound()
    {
        var result = new UpdateResult(new LauncherUpdate("0.9.1", null, null), null, Release("v0.14.2"), "0.14.0", null, "v0.9.0", "0.9.1", Release("v0.14.2"));

        Assert.Equal(
        [
            "Cobra Launcher 0.9.1 is available (you have 0.9.0): Configuration → General → Update.",
            "min-ed-launcher 0.14.2 is available (you have 0.14.0): Configuration → General → Install selected version.",
        ], UpdateCheck.Messages(result, installed: true, manual: false));
        Assert.StartsWith("Cobra Launcher 0.9.1 is available (you have 0.9.0): Configuration → General → Open download page.",
            UpdateCheck.Messages(result, installed: false, manual: false)[0]);
    }

    [Fact]
    public void Messages_UpToDate_OnlyWhenAskedFor_WithBothVersions()
    {
        var nothing = new UpdateResult(null, null, null, "0.14.0", null, "v0.9.0", "0.9.0", Release("v0.14.0"));

        Assert.Empty(UpdateCheck.Messages(nothing, installed: true, manual: false));
        Assert.Equal(
        [
            "Cobra Launcher is up to date (you have 0.9.0, newest release 0.9.0).",
            "min-ed-launcher is up to date (you have 0.14.0, newest release 0.14.0).",
        ], UpdateCheck.Messages(nothing, installed: true, manual: true));
    }

    [Fact]
    public void Messages_UnreadableMinEdVersion_IsNotCalledUpToDate()
    {
        var unknown = new UpdateResult(null, null, null, "unknown version", null, "v0.9.0", "0.9.0", Release("v0.14.0"));

        Assert.Equal("min-ed-launcher's version (unknown version) couldn't be read, so it wasn't compared with the releases.",
            UpdateCheck.Messages(unknown, installed: false, manual: true)[1]);
    }

    [Fact]
    public void Messages_NothingPublished_OrUnknownVersion()
    {
        var none = new UpdateResult(null, null, null, null, null, "", null);

        Assert.Equal(["Cobra Launcher is up to date (you have an unknown version, no release published yet)."],
            UpdateCheck.Messages(none, installed: false, manual: true));
    }

    [Fact]
    public void Messages_Errors_AreOneLineEach()
    {
        var failed = new UpdateResult(null, "offline", null, "0.14.0", "rate limit");

        Assert.Equal(["Couldn't check for Cobra Launcher updates: offline", "Couldn't check for min-ed-launcher updates: rate limit"],
            UpdateCheck.Messages(failed, installed: false, manual: false));
        Assert.False(failed.LauncherChecked);
    }
}
