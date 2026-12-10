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
}
