namespace ed_min_launcher_gui.Tests;

/// <summary>Injected LocalAppData only: nothing here touches the real one.</summary>
public sealed class AppFoldersTests
{
    private const string Local = @"C:\Users\Someone\AppData\Local";

    [Fact]
    public void Folders_UnderTheGivenLocalAppData()
    {
        Assert.Equal(@"C:\Users\Someone\AppData\Local\ed-min-launcher-gui", AppFolders.Release(Local));
        Assert.Equal(@"C:\Users\Someone\AppData\Local\min-ed-launcher", AppFolders.MinEdLauncher(Local));
#if DEBUG
        Assert.Equal(@"C:\Users\Someone\AppData\Local\ed-min-launcher-gui-dev", AppFolders.Ours(Local));
#else
        Assert.Equal(AppFolders.Release(Local), AppFolders.Ours(Local));
#endif
        Assert.Equal(Path.Combine(AppFolders.Ours(Local), "launcher_gui_logs"), AppFolders.LogsFallback(Local));
    }

    [Fact]
    public void ReleaseMutexName_IsUnchanged()
    {
        // The v0.7/v0.8.0 name for the Release folder: changing it would let an older and a newer main window run together unwarned.
        Assert.Equal(@"Local\ed-min-launcher-gui-7672816361B89D3C100BB7C20A939376", MainWindowLock.MutexName(AppFolders.Release(Local)));
    }

    [Fact]
    public void DevAndReleaseBuilds_HaveDifferentLocks()
    {
        Assert.NotEqual(MainWindowLock.MutexName(AppFolders.Release(Local)), MainWindowLock.MutexName(Path.Combine(Local, AppFolders.DevName)));
    }
}
