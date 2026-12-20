namespace ed_min_launcher_gui.Tests;

public sealed class OptionSetsTests : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly OptionsSwap swap;
    private readonly OptionSets sets;

    public OptionSetsTests()
    {
        this.swap = new OptionsSwap(OptionsKind.Bindings, this.temp.Dir("Options"), this.temp.Dir("ours"), () => false);
        this.sets = new OptionSets(this.swap);
    }

    public void Dispose() => this.temp.Dispose();

    private static void Write(string folder, string name, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, name))!);
        File.WriteAllText(Path.Combine(folder, name), text);
    }

    private void GameBindings()
    {
        Write(this.swap.GameFolder, "Custom.4.2.binds", "game's own");
        Write(this.swap.GameFolder, "Custom.4.2.binds.backup", "backup");
        Write(this.swap.GameFolder, "BindingLoadingErrors.log", "log");
        Write(this.swap.GameFolder, @"Sub\Extra.binds", "extra");
    }

    [Fact]
    public void List_EmptyWithoutSets_SortedIgnoringCase()
    {
        Assert.Empty(this.sets.List());

        this.temp.Dir(@"ours\bindings\keyboard");
        this.temp.Dir(@"ours\bindings\HOTAS");
        this.temp.Dir(@"ours\bindings\Gamepad");

        Assert.Equal(["Gamepad", "HOTAS", "keyboard"], this.sets.List());
    }

    [Fact]
    public void SaveCurrentAs_CopiesTheGamesFolder_WithoutBackupsAndLogs()
    {
        GameBindings();

        Assert.Equal("HOTAS", this.sets.SaveCurrentAs("  HOTAS "));

        string set = this.swap.SetFolder("HOTAS");
        Assert.Equal("game's own", File.ReadAllText(Path.Combine(set, "Custom.4.2.binds")));
        Assert.Equal("extra", File.ReadAllText(Path.Combine(set, "Sub", "Extra.binds")));
        Assert.False(File.Exists(Path.Combine(set, "Custom.4.2.binds.backup")));
        Assert.False(File.Exists(Path.Combine(set, "BindingLoadingErrors.log")));
    }

    [Fact]
    public void SaveCurrentAs_FailedCopyWithAFailedCleanup_StillReportsWhyTheSaveFailed()
    {
        // a.binds is read-only, so its copy is too and deleting the half-done set fails with UnauthorizedAccessException.
        // b.binds is locked, so the copy fails. The user must see the copy error, not the cleanup's.
        Write(this.swap.GameFolder, "a.binds", "a");
        Write(this.swap.GameFolder, "b.binds", "b");
        string readOnly = Path.Combine(this.swap.GameFolder, "a.binds");
        File.SetAttributes(readOnly, FileAttributes.ReadOnly);
        string set = this.swap.SetFolder("HOTAS");
        try
        {
            using (new FileStream(Path.Combine(this.swap.GameFolder, "b.binds"), FileMode.Open, FileAccess.Read, FileShare.None))
            {
                IOException error = Assert.Throws<IOException>(() => this.sets.SaveCurrentAs("HOTAS"));
                Assert.StartsWith("Couldn't save set HOTAS", error.Message);
            }
        }
        finally
        {
            File.SetAttributes(readOnly, FileAttributes.Normal);
            if (File.Exists(Path.Combine(set, "a.binds")))
            {
                File.SetAttributes(Path.Combine(set, "a.binds"), FileAttributes.Normal);
            }
        }
    }

    [Fact]
    public async Task Rename_WaitsWhileTheSwapIsBusy()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        this.temp.Dir(@"ours\bindings\HOTAS");
        using var held = new ManualResetEventSlim();
        using var release = new ManualResetEventSlim();

        // A swap in progress on another thread: it holds the lock until released.
        Task holder = Task.Run(() => this.swap.Locked(() =>
        {
            held.Set();
            release.Wait(token);
            return true;
        }), token);
        held.Wait(token);

        Task<string> rename = Task.Run(() => this.sets.Rename("HOTAS", "Stick"), token);
        Task first = await Task.WhenAny(rename, Task.Delay(300, token));
        Assert.NotSame(rename, first);
        Assert.True(Directory.Exists(this.swap.SetFolder("HOTAS")));

        release.Set();
        await holder;
        Assert.Equal("Stick", await rename);
        Assert.Equal(["Stick"], this.sets.List());
    }

    [Fact]
    public void SaveCurrentAs_WhileSwapped_CopiesTheGamesOwnFolder()
    {
        GameBindings();
        this.sets.SaveCurrentAs("HOTAS");
        File.WriteAllText(Path.Combine(this.swap.SetFolder("HOTAS"), "Custom.4.2.binds"), "hotas");
        Assert.True(this.swap.SwapIn("HOTAS", _ => { }));

        this.sets.SaveCurrentAs("Copy");

        Assert.Equal("game's own", File.ReadAllText(Path.Combine(this.swap.SetFolder("Copy"), "Custom.4.2.binds")));
    }

    [Fact]
    public void SaveCurrentAs_NoGameFolder_Throws()
    {
        IOException e = Assert.Throws<IOException>(() => this.sets.SaveCurrentAs("HOTAS"));
        Assert.Contains("Start the game once", e.Message);
        Assert.Empty(this.sets.List());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a/b")]
    [InlineData("a:b")]
    [InlineData("ends.")]
    [InlineData("..")]
    [InlineData("CON")]
    [InlineData("com1.txt")]
    [InlineData("hotas")]
    public void CheckName_Refuses(string name)
    {
        this.temp.Dir(@"ours\bindings\HOTAS");

        Assert.NotNull(this.sets.CheckName(name));
    }

    [Theory]
    [InlineData("HOTAS 2")]
    [InlineData("Keyboard & mouse")]
    [InlineData("v1.2")]
    [InlineData("Console")]
    public void CheckName_Accepts(string name) => Assert.Null(this.sets.CheckName(name));

    [Fact]
    public void CheckName_LongName_Refused() => Assert.NotNull(this.sets.CheckName(new string('a', OptionSets.MaxNameLength + 1)));

    [Fact]
    public void Rename_MovesTheSetAndItsBackups_CaseOnlyWorksToo()
    {
        Write(this.swap.SetFolder("HOTAS"), "a.binds", "A");
        Write(Path.Combine(this.swap.BackupsFolder, "HOTAS", "20261208-201530"), "a.binds", "old");

        Assert.Equal("Stick", this.sets.Rename("HOTAS", "Stick"));
        Assert.Equal(["Stick"], this.sets.List());
        Assert.True(Directory.Exists(Path.Combine(this.swap.BackupsFolder, "Stick", "20261208-201530")));

        this.sets.Rename("Stick", "STICK");
        Assert.Equal(["STICK"], this.sets.List());
        Assert.Equal(["STICK"], Directory.GetDirectories(this.swap.BackupsFolder).Select(d => Path.GetFileName(d)));
    }

    [Fact]
    public void Rename_ToAnExistingName_Throws()
    {
        this.temp.Dir(@"ours\bindings\HOTAS");
        this.temp.Dir(@"ours\bindings\Keyboard");

        Assert.Throws<IOException>(() => this.sets.Rename("HOTAS", "keyboard"));
        Assert.Equal(["HOTAS", "Keyboard"], this.sets.List());
    }

    [Fact]
    public void RenameAndDelete_RefusedWhileLinkedIn()
    {
        GameBindings();
        this.sets.SaveCurrentAs("HOTAS");
        this.swap.SwapIn("HOTAS", _ => { });

        Assert.Contains("in use", Assert.Throws<IOException>(() => this.sets.Rename("HOTAS", "Stick")).Message);
        Assert.Contains("in use", Assert.Throws<IOException>(() => this.sets.Delete("hotas")).Message);
        Assert.Equal(["HOTAS"], this.sets.List());
    }

    /// <summary>The folders in backups\deleted-bindings, each with its version folders.</summary>
    private string[] Deleted() =>
        Directory.Exists(this.swap.DeletedBackupsFolder)
            ? [.. Directory.GetDirectories(this.swap.DeletedBackupsFolder).SelectMany(d => Directory.GetDirectories(d).Select(v => Path.GetFileName(d)!.Split(' ')[0] + "/" + Path.GetFileName(v)))]
            : [];

    [Fact]
    public void Delete_RemovesTheSet_VersionsMoveAside()
    {
        Write(this.swap.SetFolder("HOTAS"), "a.binds", "A");
        this.temp.Dir(Path.Combine("ours", "backups", "bindings", "HOTAS", "20261208-201530"));

        this.sets.Delete("HOTAS");

        Assert.Empty(this.sets.List());
        Assert.False(Directory.Exists(Path.Combine(this.swap.BackupsFolder, "HOTAS")));
        Assert.Equal(["HOTAS/20261208-201530"], Deleted());
    }

    [Fact]
    public void SaveCurrentAs_OverLeftoverVersions_MovesThemAside()
    {
        GameBindings();
        // Left by a set of this name deleted before v0.12.2.
        this.temp.Dir(Path.Combine("ours", "backups", "bindings", "HOTAS", "20261208-201530"));

        this.sets.SaveCurrentAs("HOTAS");

        Assert.Empty(new SetVersions(this.swap).List("HOTAS"));
        Assert.Equal(["HOTAS/20261208-201530"], Deleted());
    }

    [Fact]
    public void Rename_VersionsThatCantMove_StillRenamesTheSet_AndWarns()
    {
        List<string> warned = [];
        var swap = new OptionsSwap(OptionsKind.Bindings, this.temp.Dir("Options"), this.temp.Dir("ours"), () => false) { Warn = warned.Add };
        var sets = new OptionSets(swap);
        Write(swap.SetFolder("Pad"), "a.binds", "A");
        string leftover = Path.Combine(swap.BackupsFolder, "HOTAS", "20261208-201530");
        Write(leftover, "a.binds", "old");

        // An open file without delete sharing: the leftover folder can't be moved aside.
        using (OpenHandle.Hold(Path.Combine(leftover, "a.binds"), 0x1 | 0x2))
        {
            Assert.Equal("HOTAS", sets.Rename("Pad", "HOTAS"));
        }

        Assert.Equal(["HOTAS"], sets.List());
        Assert.Contains("couldn't be moved along", Assert.Single(warned));
    }

    [Fact]
    public void Rename_OntoLeftoverVersions_MovesThemAside_AndKeepsItsOwn()
    {
        Write(this.swap.SetFolder("Pad"), "a.binds", "A");
        this.temp.Dir(Path.Combine("ours", "backups", "bindings", "Pad", "20261210-100000"));
        this.temp.Dir(Path.Combine("ours", "backups", "bindings", "HOTAS", "20261208-201530"));

        this.sets.Rename("Pad", "HOTAS");

        Assert.Equal(["20261210-100000"], new SetVersions(this.swap).List("HOTAS").Select(v => Path.GetFileName(v.Folder)));
        Assert.Equal(["HOTAS/20261208-201530"], Deleted());
    }
}
