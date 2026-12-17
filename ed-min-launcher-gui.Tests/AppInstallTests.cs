namespace ed_min_launcher_gui.Tests;

/// <summary>Path rules only: nothing here asks Velopack about the real install.</summary>
public sealed class AppInstallTests
{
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
