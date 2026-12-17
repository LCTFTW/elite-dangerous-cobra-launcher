using System.Globalization;
using System.Net;
using System.Security.Cryptography;
using System.Text;

namespace ed_min_launcher_gui.Tests;

public sealed class MinEdLauncherInstallerTests
{
    private const string Base = "https://github.com/rfvgyhn/min-ed-launcher/releases/download/";
    private const string Hex = "0123456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef";

    private static string Release(string tag, string url, string? digest = null, long? size = null, bool prerelease = false, bool draft = false)
    {
        string digestJson = digest == null ? "" : $", \"digest\": \"{digest}\"";
        string sizeJson = size == null ? "" : $", \"size\": {size}";
        return $$"""
            { "tag_name": "{{tag}}", "draft": {{draft.ToString().ToLowerInvariant()}}, "prerelease": {{prerelease.ToString().ToLowerInvariant()}},
              "assets": [
                { "name": "min-ed-launcher_{{tag}}_linux-x64.tar.gz", "browser_download_url": "{{Base}}{{tag}}/linux.tar.gz" },
                { "name": "min-ed-launcher_{{tag}}_win-x64.zip", "browser_download_url": "{{url}}"{{digestJson}}{{sizeJson}} } ] }
            """;
    }

    [Fact]
    public void ParseReleases_ReadsDigestAndSize_NewestFirst()
    {
        string json = "[" + Release("v0.13.0", Base + "v0.13.0/a_win-x64.zip") + ","
            + Release("v0.14.0", Base + "v0.14.0/a_win-x64.zip", "sha256:" + Hex, 1234) + "]";

        IReadOnlyList<MinEdRelease> releases = MinEdLauncherInstaller.ParseReleases(json);

        Assert.Equal(["v0.14.0", "v0.13.0"], releases.Select(r => r.Tag));
        Assert.Equal(Convert.FromHexString(Hex), releases[0].Sha256);
        Assert.Equal(1234, releases[0].Size);
        Assert.Null(releases[1].Sha256);
        Assert.Null(releases[1].Size);
    }

    [Fact]
    public void ParseReleases_SkipsDraftsPrereleasesAndForeignUrls()
    {
        string json = "["
            + Release("v0.15.0", Base + "v0.15.0/a_win-x64.zip", prerelease: true) + ","
            + Release("v0.16.0", Base + "v0.16.0/a_win-x64.zip", draft: true) + ","
            + Release("v0.17.0", "https://example.com/min-ed-launcher/a_win-x64.zip") + ","
            + Release("v0.14.0", Base + "v0.14.0/a_win-x64.zip") + "]";

        Assert.Equal(["v0.14.0"], MinEdLauncherInstaller.ParseReleases(json).Select(r => r.Tag));
    }

    [Theory]
    [InlineData(Base + "v0.14.0/min-ed-launcher_v0.14.0_win-x64.zip", true)]
    [InlineData("http://github.com/rfvgyhn/min-ed-launcher/releases/download/v0.14.0/a.zip", false)]
    [InlineData("https://github.com/someone/min-ed-launcher/releases/download/v0.14.0/a.zip", false)]
    [InlineData("https://github.com/rfvgyhn/min-ed-launcher/releases/download/../../../evil/a.zip", false)]
    [InlineData("https://github.com.evil.example/rfvgyhn/min-ed-launcher/releases/download/a.zip", false)]
    [InlineData(Base, false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsAllowedDownloadUrl(string? url, bool expected)
    {
        Assert.Equal(expected, MinEdLauncherInstaller.IsAllowedDownloadUrl(url));
    }

    [Theory]
    [InlineData("sha256:" + Hex, true)]
    [InlineData("SHA256:" + Hex, true)]
    [InlineData("sha512:" + Hex, false)]
    [InlineData("sha256:abc", false)]
    [InlineData("sha256:" + "zz23456789abcdef0123456789abcdef0123456789abcdef0123456789abcdef", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void ParseSha256Digest(string? digest, bool parsed)
    {
        Assert.Equal(parsed, MinEdLauncherInstaller.ParseSha256Digest(digest) != null);
    }

    [Fact]
    public void DownloadLimit_IsSizePlusSlack_OrTheDefault()
    {
        Assert.Equal(1000 + MinEdLauncherInstaller.DownloadSlack, MinEdLauncherInstaller.DownloadLimit(1000));
        Assert.Equal(MinEdLauncherInstaller.DefaultDownloadLimit, MinEdLauncherInstaller.DownloadLimit(null));
        Assert.Equal(MinEdLauncherInstaller.DefaultDownloadLimit, MinEdLauncherInstaller.DownloadLimit(0));
    }

    [Fact]
    public void HashMatches_ComparesTheFilesSha256()
    {
        using var temp = new TempFolder();
        temp.Write("a.zip", "hello");
        byte[] right = SHA256.HashData(Encoding.UTF8.GetBytes("hello"));
        byte[] wrong = SHA256.HashData(Encoding.UTF8.GetBytes("hellp"));

        Assert.True(MinEdLauncherInstaller.HashMatches(temp.File("a.zip"), right));
        Assert.False(MinEdLauncherInstaller.HashMatches(temp.File("a.zip"), wrong));
    }

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "0", true)]
    [InlineData(HttpStatusCode.TooManyRequests, "0", true)]
    [InlineData(HttpStatusCode.Forbidden, "12", false)]
    [InlineData(HttpStatusCode.Forbidden, null, false)]
    [InlineData(HttpStatusCode.NotFound, "0", false)]
    public void RateLimitMessage_OnlyForAnExhaustedLimit(HttpStatusCode status, string? remaining, bool expected)
    {
        Assert.Equal(expected, MinEdLauncherInstaller.RateLimitMessage(status, remaining, "1700000000") != null);
    }

    [Fact]
    public void RateLimitMessage_ShowsTheResetTimeInLocalTime()
    {
        string expected = DateTimeOffset.FromUnixTimeSeconds(1700000000).ToLocalTime().ToString("HH:mm", CultureInfo.InvariantCulture);

        Assert.Equal("GitHub's rate limit for this PC is used up; try again after " + expected + ".",
            MinEdLauncherInstaller.RateLimitMessage(HttpStatusCode.Forbidden, "0", "1700000000"));
        Assert.EndsWith("after an hour.", MinEdLauncherInstaller.RateLimitMessage(HttpStatusCode.Forbidden, "0", "soon"));
    }

    [Fact]
    public void PlaceExe_ReplacesTheLauncher_AndLeavesNoNewFile()
    {
        using var temp = new TempFolder();
        string game = temp.Dir("game");
        File.WriteAllText(Path.Combine(game, MinEdLauncherInstaller.ExeName), "old");
        temp.Write("extracted.exe", "new");

        string placed = MinEdLauncherInstaller.PlaceExe(temp.File("extracted.exe"), game);

        Assert.Equal(Path.Combine(game, MinEdLauncherInstaller.ExeName), placed);
        Assert.Equal("new", File.ReadAllText(placed));
        Assert.False(File.Exists(placed + ".new"));
    }

    [Fact]
    public void PlaceExe_OnFailure_KeepsTheOldLauncher_AndDeletesTheNewFile()
    {
        using var temp = new TempFolder();
        string game = temp.Dir("game");
        string exe = Path.Combine(game, MinEdLauncherInstaller.ExeName);
        File.WriteAllText(exe, "old");
        temp.Write("extracted.exe", "new");

        // An open handle without delete sharing makes the move fail, like a running launcher would.
        using (new FileStream(exe, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Exception ex = Assert.ThrowsAny<Exception>(() => MinEdLauncherInstaller.PlaceExe(temp.File("extracted.exe"), game));
            Assert.True(ex is IOException or UnauthorizedAccessException, ex.GetType().Name);
        }

        Assert.Equal("old", File.ReadAllText(exe));
        Assert.False(File.Exists(exe + ".new"));
    }

    [Fact]
    public void CompatibleVersion_IsThe014Line()
    {
        Assert.True(MinEdLauncherInstaller.IsCompatible(new MinEdRelease(new Version(0, 14, 1), "v0.14.1", Base + "x")));
        Assert.False(MinEdLauncherInstaller.IsCompatible(new MinEdRelease(new Version(0, 15, 0), "v0.15.0", Base + "x")));
        Assert.False(MinEdLauncherInstaller.IsCompatible(new MinEdRelease(new Version(0, 1, 4), "v0.1.4", Base + "x")));
    }
}
