namespace ed_min_launcher_gui.Tests;

/// <summary>A fake LocalAppData in a temp folder; never the real one.</summary>
public sealed class EdupDetectorTests : IDisposable
{
    private readonly TempFolder dir = new();

    public void Dispose() => dir.Dispose();

    private string MakeExe(string folder)
    {
        string path = Path.Combine(dir.Dir(Path.Combine(folder, "launcher")), "ed-up-launcher.exe");
        File.WriteAllText(path, "");
        return path;
    }

    [Fact]
    public void Edup_IsPreferred_OverEdvr()
    {
        MakeExe("EDVR");
        string edup = MakeExe("EDUP");

        Assert.Equal(edup, EdupDetector.Find(dir.Path));
    }

    [Fact]
    public void Edvr_IsTheFallback() => Assert.Equal(MakeExe("EDVR"), EdupDetector.Find(dir.Path));

    [Fact]
    public void NothingInstalled_GivesNull()
    {
        dir.Dir(Path.Combine("EDUP", "launcher"));

        Assert.Null(EdupDetector.Find(dir.Path));
        Assert.Null(EdupDetector.Find(""));
    }

    [Fact]
    public void NewApp_IsPreLaunch_DefaultOn_WithTheHook()
    {
        CompanionApp app = EdupDetector.NewApp(@"C:\L\ed-up-launcher.exe");

        Assert.Equal("ED-UP update", app.Name);
        Assert.Equal(@"C:\L\ed-up-launcher.exe", app.Path);
        Assert.Equal("--update --install --dir \"{productDir}\"", app.Args);
        Assert.True(app.IsPreLaunch);
        Assert.True(app.DefaultOn);
        Assert.False(app.KillOnQuit);
    }
}
