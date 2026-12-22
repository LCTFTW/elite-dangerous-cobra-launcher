namespace ed_min_launcher_gui.Tests;

/// <summary>The v0.8 one-time copy of the settings files. Both folders are temp folders, never the real ones.</summary>
public sealed class SettingsMigrationTests : IDisposable
{
    private readonly TempFolder oldDir = new();
    private readonly TempFolder root = new();

    private string newFolder => Path.Combine(root.Path, "ed-min-launcher-gui");

    public void Dispose()
    {
        oldDir.Dispose();
        root.Dispose();
    }

    [Fact]
    public void CopiesTheFilesThatExist_AndLeavesTheOldOnesAsTheyAre()
    {
        oldDir.Write(AppStore.SettingsFile, "{\"autoRun\": true}");
        oldDir.Write(AppStore.ProfilesFile, "[]");

        SettingsMigration.Result result = SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path);

        Assert.True(result.Copied);
        Assert.False(result.Failed);
        Assert.Contains(AppStore.ProfilesFile, result.Message);
        Assert.Equal(new[] { AppStore.SettingsFile, AppStore.ProfilesFile }.Order(StringComparer.Ordinal),
            Directory.GetFiles(newFolder).Select(f => Path.GetFileName(f)!).Order(StringComparer.Ordinal));
        Assert.Equal("{\"autoRun\": true}", File.ReadAllText(Path.Combine(newFolder, AppStore.SettingsFile)));
        Assert.Equal([AppStore.ProfilesFile, AppStore.SettingsFile], oldDir.FileNames());
        Assert.Equal("[]", oldDir.Read(AppStore.ProfilesFile));
    }

    [Fact]
    public void DoesNothing_WhenTheNewFolderHasAnyOfTheFiles()
    {
        oldDir.Write(AppStore.SettingsFile, "{}");
        oldDir.Write(AppStore.CmdrsFile, "[]");
        Directory.CreateDirectory(newFolder);
        File.WriteAllText(Path.Combine(newFolder, AppStore.CompanionsFile), "[]");

        SettingsMigration.Result result = SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path);

        Assert.False(result.Copied);
        Assert.False(result.Failed);
        Assert.Null(result.Message);
        Assert.Equal([AppStore.CompanionsFile], Directory.GetFiles(newFolder).Select(f => Path.GetFileName(f)!));
    }

    [Fact]
    public void DoesNothing_WhenTheOldFolderHasNone()
    {
        SettingsMigration.Result result = SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path);

        Assert.Null(result.Message);
        Assert.False(Directory.Exists(newFolder));
    }

    [Fact]
    public void LeavesOtherFilesInTheOldFolderAlone()
    {
        // min-ed-launcher keeps its settings and stored logins next to the old files: never copied, read or changed.
        oldDir.Write(AppStore.CmdrsFile, "[]");
        oldDir.Write("settings.json", "{\"min-ed\": 1}");
        oldDir.Write(".frontier-alias.cred", "secret");
        DateTime before = File.GetLastWriteTimeUtc(oldDir.File(".frontier-alias.cred"));

        SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path);

        Assert.Equal([AppStore.CmdrsFile], Directory.GetFiles(newFolder).Select(f => Path.GetFileName(f)!));
        Assert.Equal("secret", oldDir.Read(".frontier-alias.cred"));
        Assert.Equal(before, File.GetLastWriteTimeUtc(oldDir.File(".frontier-alias.cred")));
        Assert.Equal("{\"min-ed\": 1}", oldDir.Read("settings.json"));
    }

    [Fact]
    public void AFailedCopy_LeavesNoFilesInTheNewFolder()
    {
        oldDir.Write(AppStore.SettingsFile, "{}");
        oldDir.Write(AppStore.ProfilesFile, "[]");

        SettingsMigration.Result result;
        using (new FileStream(oldDir.File(AppStore.ProfilesFile), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            result = SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path);
        }

        Assert.False(result.Copied);
        Assert.True(result.Failed);
        Assert.Contains("next start tries again", result.Message);
        Assert.Empty(Directory.GetFiles(newFolder));

        // The next start succeeds.
        Assert.True(SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path).Copied);
    }

    [Fact]
    public void AnIncompleteCopy_IsRedoneOnTheNextStart()
    {
        // A copy that failed and couldn't clean up: the marker and one stale file are left in the new folder.
        oldDir.Write(AppStore.SettingsFile, "{\"autoRun\": true}");
        oldDir.Write(AppStore.ProfilesFile, "[]");
        Directory.CreateDirectory(newFolder);
        File.WriteAllText(Path.Combine(newFolder, AppStore.SettingsFile), "stale");
        File.WriteAllText(Path.Combine(newFolder, SettingsMigration.MarkerFile), "");
        Assert.True(SettingsMigration.IsPending(newFolder, oldDir.Path));

        SettingsMigration.Result result = SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path);

        Assert.True(result.Copied);
        Assert.Equal("{\"autoRun\": true}", File.ReadAllText(Path.Combine(newFolder, AppStore.SettingsFile)));
        Assert.Equal("[]", File.ReadAllText(Path.Combine(newFolder, AppStore.ProfilesFile)));
        Assert.False(File.Exists(Path.Combine(newFolder, SettingsMigration.MarkerFile)));
        Assert.False(SettingsMigration.IsPending(newFolder, oldDir.Path));
    }

    [Fact]
    public void ARedoThatFailsToo_KeepsTheMarker_SoTheNextStartCopiesAgain()
    {
        oldDir.Write(AppStore.SettingsFile, "{}");
        oldDir.Write(AppStore.ProfilesFile, "[]");
        Directory.CreateDirectory(newFolder);
        File.WriteAllText(Path.Combine(newFolder, AppStore.CmdrsFile), "left over");
        File.WriteAllText(Path.Combine(newFolder, SettingsMigration.MarkerFile), "");

        using (new FileStream(oldDir.File(AppStore.SettingsFile), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            Assert.True(SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path).Failed);
        }

        Assert.True(SettingsMigration.IsPending(newFolder, oldDir.Path));
        Assert.True(SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path).Copied);
        Assert.Equal("[]", File.ReadAllText(Path.Combine(newFolder, AppStore.ProfilesFile)));
    }

    [Fact]
    public void AMarkerWithoutOldFiles_IsDropped_AndTheNewFolderKept()
    {
        Directory.CreateDirectory(newFolder);
        File.WriteAllText(Path.Combine(newFolder, AppStore.ProfilesFile), "[]");
        File.WriteAllText(Path.Combine(newFolder, SettingsMigration.MarkerFile), "");

        SettingsMigration.Result result = SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path);

        Assert.Null(result.Message);
        Assert.Equal([AppStore.ProfilesFile], Directory.GetFiles(newFolder).Select(f => Path.GetFileName(f)!));
    }

    [Fact]
    public void IsPending_OnlyBeforeTheFirstCopy()
    {
        Assert.False(SettingsMigration.IsPending(newFolder, oldDir.Path));   // nothing anywhere

        oldDir.Write(AppStore.CmdrsFile, "[]");
        Assert.True(SettingsMigration.IsPending(newFolder, oldDir.Path));

        SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path);
        Assert.False(SettingsMigration.IsPending(newFolder, oldDir.Path));
    }

    [Fact]
    public void WaitUntilDone_TrueAtOnce_WhenNothingIsPending()
    {
        Assert.True(SettingsMigration.WaitUntilDone(newFolder, oldDir.Path, TimeSpan.Zero, TimeSpan.FromMilliseconds(10)));
    }

    [Fact]
    public void WaitUntilDone_False_WhenTheCopyDoesntFinishInTime()
    {
        oldDir.Write(AppStore.CmdrsFile, "[]");

        Assert.False(SettingsMigration.WaitUntilDone(newFolder, oldDir.Path, TimeSpan.FromMilliseconds(50), TimeSpan.FromMilliseconds(10)));
    }

    [Fact]
    public async Task WaitUntilDone_True_OnceTheFirstWindowHasCopied()
    {
        // The second main window waits while the first one copies.
        oldDir.Write(AppStore.CmdrsFile, "[]");
        Task<bool> waiting = Task.Run(() => SettingsMigration.WaitUntilDone(newFolder, oldDir.Path, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(10)), TestContext.Current.CancellationToken);
        await Task.Delay(50, TestContext.Current.CancellationToken);

        SettingsMigration.CopyFromOldFolder(newFolder, oldDir.Path);

        Assert.True(await waiting);
    }
}
