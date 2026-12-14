namespace ed_min_launcher_gui.Tests;

/// <summary>Only the checks and the start info: nothing is started.</summary>
public sealed class MinEdLauncherLoginTests : IDisposable
{
    private readonly TempFolder temp = new();

    public void Dispose() => this.temp.Dispose();

    private string fakeExe()
    {
        this.temp.Write("MinEdLauncher.exe", "not a real exe");
        return this.temp.File("MinEdLauncher.exe");
    }

    [Fact]
    public void StartInfo_LogsInTheAliasWithADryRun_InItsOwnWindow()
    {
        var psi = MinEdLauncherLogin.StartInfo(this.temp.Path, @"C:\Games\ED\MinEdLauncher.exe", " cmdr1 ");

        Assert.Equal(@"C:\Games\ED\MinEdLauncher.exe", psi.FileName);
        Assert.Equal(["/frontier", "cmdr1", "/dryrun"], psi.ArgumentList);
        Assert.Equal(this.temp.Path, psi.WorkingDirectory);
        Assert.False(psi.UseShellExecute);
        Assert.False(psi.CreateNoWindow);
        Assert.False(psi.RedirectStandardInput);
        Assert.False(psi.RedirectStandardOutput);
        Assert.False(psi.RedirectStandardError);
    }

    [Fact]
    public void StartInfo_HasNoSteamVariables()
    {
        var psi = MinEdLauncherLogin.StartInfo(this.temp.Path, @"C:\Games\ED\MinEdLauncher.exe", "cmdr1");

        Assert.DoesNotContain(psi.Environment.Keys, k => k.StartsWith("Steam", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void Problem_IsNull_WhenFolderExeAndAliasAreThere()
    {
        Assert.Null(MinEdLauncherLogin.Problem(this.temp.Path, fakeExe(), "cmdr1"));
    }

    [Fact]
    public void Problem_NamesWhatIsMissing()
    {
        string exe = fakeExe();
        string missingDir = Path.Combine(this.temp.Path, "missing");

        Assert.Contains("Elite Dangerous folder", MinEdLauncherLogin.Problem("", exe, "cmdr1"));
        Assert.Contains("Elite Dangerous folder", MinEdLauncherLogin.Problem(missingDir, exe, "cmdr1"));
        Assert.Contains("isn't installed", MinEdLauncherLogin.Problem(this.temp.Path, Path.Combine(this.temp.Path, "Other.exe"), "cmdr1"));
        Assert.Contains("no alias", MinEdLauncherLogin.Problem(this.temp.Path, exe, " "));
    }

    [Fact]
    public void Start_RefusesWithoutStarting_WhenSomethingIsMissing()
    {
        Assert.NotNull(MinEdLauncherLogin.Start(this.temp.Path, Path.Combine(this.temp.Path, "MinEdLauncher.exe"), "cmdr1"));
    }
}
