namespace ed_min_launcher_gui.Tests;

/// <summary>Path rules only: nothing here asks Velopack about the real install.</summary>
public sealed class AppInstallTests
{
    [Theory]
    [InlineData(@"C:\Users\u\AppData\Local\CobraLauncher\current\", @"C:\Users\u\AppData\Local\CobraLauncher\cobra-launcher.exe")]
    [InlineData(@"C:\Users\u\AppData\Local\CobraLauncher\current", @"C:\Users\u\AppData\Local\CobraLauncher\cobra-launcher.exe")]
    [InlineData(@"C:\Users\u\AppData\Local\CobraLauncher\Current\", @"C:\Users\u\AppData\Local\CobraLauncher\cobra-launcher.exe")]
    public void StubPath_Installed_IsNextToTheCurrentFolder(string baseDirectory, string expected)
    {
        Assert.Equal(expected, AppInstall.StubPath(baseDirectory, installed: true));
    }

    [Theory]
    [InlineData(@"C:\Users\u\AppData\Local\CobraLauncher\current\", false)]
    [InlineData(@"D:\Games\Cobra\", true)]
    [InlineData("", true)]
    public void StubPath_ZipOrOtherLayout_IsNull(string baseDirectory, bool installed)
    {
        Assert.Null(AppInstall.StubPath(baseDirectory, installed));
    }

    [Fact]
    public void LaunchPath_PrefersTheStub()
    {
        Assert.Equal(@"C:\I\cobra-launcher.exe", AppInstall.LaunchPath(@"C:\I\cobra-launcher.exe", @"C:\I\current\cobra-launcher.exe"));
        Assert.Equal(@"D:\Z\cobra-launcher.exe", AppInstall.LaunchPath(null, @"D:\Z\cobra-launcher.exe"));
        Assert.Null(AppInstall.LaunchPath(null, null));
    }

    [Fact]
    public void LogFolders_Installed_SkipsTheExeFolder()
    {
        Assert.Equal([@"C:\S\launcher_gui_logs"], AppInstall.LogFolders(true, @"C:\I\current\", @"C:\S\launcher_gui_logs"));
        Assert.Equal([@"D:\Z\launcher_gui_logs", @"C:\S\launcher_gui_logs"], AppInstall.LogFolders(false, @"D:\Z\", @"C:\S\launcher_gui_logs"));
    }

    [Fact]
    public void RestartArgs_KeepTheStartArguments_ButNotSetup()
    {
        Assert.Equal(["--data-dir", @"D:\test settings"], AppInstall.RestartArgs(["--data-dir", @"D:\test settings", "--SETUP"]));
        Assert.Empty(AppInstall.RestartArgs([]));
    }

    [Fact]
    public void PackId_IsNeverTheSettingsFolder()
    {
        // Uninstall removes %LOCALAPPDATA%\<PackId>: it must not be where the settings live.
        Assert.NotEqual(AppFolders.ReleaseName, AppInstall.PackId, StringComparer.OrdinalIgnoreCase);
        Assert.NotEqual(AppFolders.DevName, AppInstall.PackId, StringComparer.OrdinalIgnoreCase);
        Assert.NotEqual(AppFolders.MinEdLauncherName, AppInstall.PackId, StringComparer.OrdinalIgnoreCase);
    }
}
