namespace ed_min_launcher_gui.Tests;

public sealed class OptionsSwapTests : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly List<string> logged = [];
    private bool gameRunning;
    private DateTime clock = new(2026, 12, 8, 20, 15, 30);

    private readonly string options;
    private readonly string ours;
    private readonly OptionsSwap swap;

    public OptionsSwapTests()
    {
        this.options = this.temp.Dir("Options");
        this.ours = this.temp.Dir("ours");
        this.swap = new OptionsSwap(OptionsKind.Bindings, this.options, this.ours, () => this.gameRunning, () => this.clock);
    }

    public void Dispose() => this.temp.Dispose();

    private void Log(string line) => this.logged.Add(line);

    private static void Write(string folder, string name, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, name))!);
        File.WriteAllText(Path.Combine(folder, name), text);
    }

    private static string Read(string folder, string name) => File.ReadAllText(Path.Combine(folder, name));

    /// <summary>The game's own Bindings and one set, "HOTAS".</summary>
    private void Setup()
    {
        Write(this.swap.GameFolder, "Custom.4.2.binds", "game's own");
        Write(this.swap.GameFolder, "StartPreset.4.start", "Custom");
        Write(this.swap.SetFolder("HOTAS"), "Custom.4.2.binds", "hotas");
        Write(this.swap.SetFolder("HOTAS"), "StartPreset.4.start", "Custom");
    }

    private string[] Backups(string set) =>
        Directory.Exists(Path.Combine(this.swap.BackupsFolder, set))
            ? [.. Directory.GetDirectories(Path.Combine(this.swap.BackupsFolder, set)).Select(d => Path.GetFileName(d)!).Order(StringComparer.Ordinal)]
            : [];

    [Fact]
    public void LoadIntoGame_KeepsTheNewBackup_BesideOldBuddhistYearOnes()
    {
        Setup();
        for (int i = 0; i < OptionsSwap.KeptBackups; i++)
        {
            Write(Path.Combine(this.swap.GameBackupsFolder, $"256911{10 + i:00}-100000"), "Custom.4.2.binds", "old");
        }

        string backup = this.swap.LoadIntoGame("HOTAS");

        Assert.Equal("game's own", Read(backup, "Custom.4.2.binds"));
        Assert.Equal(OptionsSwap.KeptBackups, Directory.GetDirectories(this.swap.GameBackupsFolder).Length);
    }

    [Fact]
    public async Task Graphics_SwapsBesideBindings_AndKeepsXmlChanges()
    {
        Setup();
        var graphics = new OptionsSwap(OptionsKind.Graphics, this.options, this.ours, () => this.gameRunning, () => this.clock);
        Write(graphics.GameFolder, "DisplaySettings.xml", "flat");
        Write(graphics.SetFolder("VR"), "DisplaySettings.xml", "vr");

        Assert.True(this.swap.SwapIn("HOTAS", Log));
        Assert.True(graphics.SwapIn("VR", Log));
        Assert.Equal("vr", Read(graphics.GameFolder, "DisplaySettings.xml"));
        Assert.Equal("hotas", Read(this.swap.GameFolder, "Custom.4.2.binds"));

        // The game changes a setting through the link.
        Write(graphics.GameFolder, "DisplaySettings.xml", "vr, changed in game");
        await graphics.RestoreWhenGameClosedAsync(TimeSpan.Zero, Log, CancellationToken.None);

        Assert.Equal(OptionsState.Normal, graphics.GetState());
        Assert.Equal("flat", Read(graphics.GameFolder, "DisplaySettings.xml"));
        Assert.Equal("vr, changed in game", Read(graphics.SetFolder("VR"), "DisplaySettings.xml"));
        Assert.Single(Directory.GetDirectories(Path.Combine(graphics.BackupsFolder, "VR")));
        Assert.False(File.Exists(graphics.StateFile));

        // The bindings swap is its own: still linked in.
        Assert.Equal(OptionsState.Swapped, this.swap.GetState());
        Assert.Equal("HOTAS", this.swap.LinkedSet());
    }

    [Fact]
    public void GetState_ReadsEachLayout()
    {
        Assert.Equal(OptionsState.Missing, this.swap.GetState());

        Setup();
        Assert.Equal(OptionsState.Normal, this.swap.GetState());

        Directory.CreateDirectory(this.swap.OriginalFolder);
        Assert.Equal(OptionsState.Conflict, this.swap.GetState());

        Directory.Delete(this.swap.GameFolder, recursive: true);
        Assert.Equal(OptionsState.HalfRestored, this.swap.GetState());

        Junction.Create(this.swap.GameFolder, this.swap.SetFolder("HOTAS"));
        Assert.Equal(OptionsState.Swapped, this.swap.GetState());
        Assert.Equal("HOTAS", this.swap.LinkedSet());

        Directory.Delete(this.swap.OriginalFolder);
        Assert.Equal(OptionsState.OriginalMissing, this.swap.GetState());

        Junction.Remove(this.swap.GameFolder);
        Junction.Create(this.swap.GameFolder, this.temp.Dir("elsewhere"));
        Assert.Equal(OptionsState.Foreign, this.swap.GetState());
        Assert.Null(this.swap.LinkedSet());
    }

    [Fact]
    public async Task Restore_WhileExplorerHasTheLinkOpen_PutsTheGamesFolderBack()
    {
        Setup();
        Assert.True(this.swap.SwapIn("HOTAS", Log));

        using (OpenHandle.Hold(this.swap.GameFolder, OpenHandle.ShareAll))
        {
            Assert.Equal(OptionsState.Swapped, this.swap.GetState());
            Assert.Equal("HOTAS", this.swap.LinkedSet());
            await this.swap.RestoreWhenGameClosedAsync(TimeSpan.Zero, Log, CancellationToken.None);
        }

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
        Assert.Equal("game's own", Read(this.swap.GameFolder, "Custom.4.2.binds"));
        Assert.Equal("hotas", Read(this.swap.SetFolder("HOTAS"), "Custom.4.2.binds"));
    }

    [Fact]
    public void SwapIn_LinksTheSet_AndKeepsTheGamesFolder()
    {
        Setup();

        Assert.True(this.swap.SwapIn("HOTAS", Log));

        Assert.Equal(OptionsState.Swapped, this.swap.GetState());
        Assert.Equal("hotas", Read(this.swap.GameFolder, "Custom.4.2.binds"));
        Assert.Equal("game's own", Read(this.swap.OriginalFolder, "Custom.4.2.binds"));
        Assert.Equal("HOTAS", this.swap.ReadState()?.Set);
        Assert.Single(Backups("HOTAS"));
        Assert.Contains(this.logged, l => l.Contains("using set HOTAS"));
    }

    [Fact]
    public void SwapIn_FirstTime_BacksUpTheGamesFolderOnce()
    {
        Setup();
        string backups = Path.Combine(this.ours, "backups");

        this.swap.SwapIn("HOTAS", Log);
        this.swap.Recover(Log);
        this.clock = this.clock.AddMinutes(5);
        this.swap.SwapIn("HOTAS", Log);

        string original = Assert.Single(Directory.GetDirectories(backups, "original-bindings-*"));
        Assert.Equal("original-bindings-20261208-201530", Path.GetFileName(original));
        Assert.Equal("game's own", Read(original, "Custom.4.2.binds"));
    }

    [Fact]
    public void SwapIn_WhileTheGameRuns_DoesNothing()
    {
        Setup();
        this.gameRunning = true;

        Assert.False(this.swap.SwapIn("HOTAS", Log));

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
        Assert.False(File.Exists(this.swap.StateFile));
        Assert.Contains(this.logged, l => l.Contains("already running"));
    }

    [Fact]
    public void SwapIn_UnknownSetOrMissingGameFolder_DoesNothing()
    {
        Assert.False(this.swap.SwapIn("HOTAS", Log));
        Assert.Contains(this.logged, l => l.Contains("doesn't exist yet"));

        Setup();
        Assert.False(this.swap.SwapIn("Keyboard", Log));
        Assert.Equal(OptionsState.Normal, this.swap.GetState());
        Assert.Contains(this.logged, l => l.Contains("set Keyboard doesn't exist"));
    }

    [Fact]
    public void SwapIn_ConflictOrForeign_TouchesNothing()
    {
        Setup();
        Write(this.swap.OriginalFolder, "Custom.4.2.binds", "older");

        Assert.False(this.swap.SwapIn("HOTAS", Log));

        Assert.Equal(OptionsState.Conflict, this.swap.GetState());
        Assert.Equal("game's own", Read(this.swap.GameFolder, "Custom.4.2.binds"));
        Assert.Equal("older", Read(this.swap.OriginalFolder, "Custom.4.2.binds"));
        Assert.Contains(this.logged, l => l.Contains("both"));
    }

    [Fact]
    public void Restore_Unchanged_DeletesTheSnapshot()
    {
        Setup();
        this.swap.SwapIn("HOTAS", Log);
        // The game writes these on every start; they don't count as changes.
        Write(this.swap.GameFolder, "Custom.4.2.binds.backup", "x");
        Write(this.swap.GameFolder, "BindingLoadingErrors.log", "x");

        this.swap.Recover(Log);

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
        Assert.Equal("game's own", Read(this.swap.GameFolder, "Custom.4.2.binds"));
        Assert.False(Directory.Exists(this.swap.OriginalFolder));
        Assert.False(File.Exists(this.swap.StateFile));
        Assert.Empty(Backups("HOTAS"));
        Assert.Equal("hotas", Read(this.swap.SetFolder("HOTAS"), "Custom.4.2.binds"));
    }

    [Fact]
    public void Restore_ChangedInGame_KeepsThePreviousVersionAsBackup()
    {
        Setup();
        this.swap.SwapIn("HOTAS", Log);
        Write(this.swap.GameFolder, "Custom.4.2.binds", "hotas, edited in game");

        this.swap.Recover(Log);

        string backup = Assert.Single(Backups("HOTAS"));
        Assert.Equal("hotas", Read(Path.Combine(this.swap.BackupsFolder, "HOTAS", backup), "Custom.4.2.binds"));
        Assert.Equal("hotas, edited in game", Read(this.swap.SetFolder("HOTAS"), "Custom.4.2.binds"));
        Assert.Equal("game's own", Read(this.swap.GameFolder, "Custom.4.2.binds"));
        Assert.Contains(this.logged, l => l.Contains("was changed in game"));
    }

    [Fact]
    public void Restore_NewBindsFile_CountsAsAChange()
    {
        Setup();
        this.swap.SwapIn("HOTAS", Log);
        Write(this.swap.GameFolder, "Custom.4.3.binds", "new preset");

        this.swap.Recover(Log);

        Assert.Single(Backups("HOTAS"));
    }

    [Fact]
    public void Restore_KeepsTheNewestTenBackups()
    {
        Setup();
        for (int i = 0; i < OptionsSwap.KeptBackups + 2; i++)
        {
            this.clock = this.clock.AddMinutes(1);
            this.swap.SwapIn("HOTAS", Log);
            Write(this.swap.GameFolder, "Custom.4.2.binds", "edit " + i);
            this.swap.Recover(Log);
        }

        string[] kept = Backups("HOTAS");
        Assert.Equal(OptionsSwap.KeptBackups, kept.Length);
        Assert.Equal("20261208-201830", kept[0]);
    }

    [Fact]
    public void Recover_WhileTheGameRuns_LeavesTheSwap()
    {
        Setup();
        this.swap.SwapIn("HOTAS", Log);
        this.gameRunning = true;

        this.swap.Recover(Log);

        Assert.Equal(OptionsState.Swapped, this.swap.GetState());
    }

    [Fact]
    public void Recover_HalfRestored_RenamesTheOriginalBack()
    {
        Setup();
        this.swap.SwapIn("HOTAS", Log);
        Junction.Remove(this.swap.GameFolder);

        this.swap.Recover(Log);

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
        Assert.Equal("game's own", Read(this.swap.GameFolder, "Custom.4.2.binds"));
        Assert.False(File.Exists(this.swap.StateFile));
        Assert.Empty(Backups("HOTAS"));
    }

    [Fact]
    public void Recover_OriginalMissing_PutsACopyOfTheSetInPlace()
    {
        Setup();
        this.swap.SwapIn("HOTAS", Log);
        Directory.Delete(this.swap.OriginalFolder, recursive: true);

        this.swap.Recover(Log);

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
        Assert.Equal("hotas", Read(this.swap.GameFolder, "Custom.4.2.binds"));
        Assert.Equal("hotas", Read(this.swap.SetFolder("HOTAS"), "Custom.4.2.binds"));
        Assert.Contains(this.logged, l => l.Contains("was missing"));
    }

    [Fact]
    public void Recover_LeftoverStateWithoutASwap_IsCleanedUp()
    {
        Setup();
        string snapshot = Path.Combine(this.swap.BackupsFolder, "HOTAS", "20261208-201530");
        Write(snapshot, "Custom.4.2.binds", "hotas");
        Write(snapshot, "StartPreset.4.start", "Custom");
        File.WriteAllText(this.swap.StateFile, "{\"kind\":\"Bindings\",\"set\":\"HOTAS\",\"snapshot\":" +
            System.Text.Json.JsonSerializer.Serialize(snapshot) + ",\"startedUtc\":\"2026-12-08T19:15:30Z\"}");

        this.swap.Recover(Log);

        Assert.False(File.Exists(this.swap.StateFile));
        Assert.False(Directory.Exists(snapshot));
        Assert.Empty(this.logged);
    }

    [Fact]
    public void Recover_RestoredButNotCompared_KeepsTheSnapshotOfAChangedSet()
    {
        // The folder was put back, but comparing failed (e.g. a locked file): the state file is still there.
        Setup();
        Assert.True(this.swap.SwapIn("HOTAS", Log));
        Write(this.swap.GameFolder, "Custom.4.2.binds", "changed in game");
        Junction.Remove(this.swap.GameFolder);
        Directory.Move(this.swap.OriginalFolder, this.swap.GameFolder);
        Assert.Equal(OptionsState.Normal, this.swap.GetState());

        this.swap.Recover(Log);

        Assert.False(File.Exists(this.swap.StateFile));
        string kept = Assert.Single(Backups("HOTAS"));
        Assert.Equal("hotas", Read(Path.Combine(this.swap.BackupsFolder, "HOTAS", kept), "Custom.4.2.binds"));
    }

    [Fact]
    public void Recover_SetLinkedByTheOtherBuild_SaysSoAndTouchesNothing()
    {
        Setup();
        string root = this.temp.Dir("builds");
        var release = new OptionsSwap(OptionsKind.Bindings, this.options, Path.Combine(root, "ed-min-launcher-gui"), () => false);
        var debug = new OptionsSwap(OptionsKind.Bindings, this.options, Path.Combine(root, "ed-min-launcher-gui-dev"), () => false);
        Write(release.SetFolder("HOTAS"), "Custom.4.2.binds", "hotas");
        Assert.True(release.SwapIn("HOTAS", Log));
        this.logged.Clear();

        debug.Recover(Log);

        Assert.Equal(OptionsState.Foreign, debug.GetState());
        Assert.Equal(OptionsState.Swapped, release.GetState());
        Assert.Contains(this.logged, l => l.Contains("other build", StringComparison.Ordinal) && l.Contains("HOTAS", StringComparison.Ordinal));
    }

    [Fact]
    public void Recover_NeverDeletesASnapshotOutsideTheBackupsFolder()
    {
        Setup();
        string elsewhere = this.temp.Dir("precious");
        Write(elsewhere, "keep.txt", "x");
        File.WriteAllText(this.swap.StateFile, "{\"set\":\"HOTAS\",\"snapshot\":" + System.Text.Json.JsonSerializer.Serialize(elsewhere) + "}");

        this.swap.Recover(Log);

        Assert.True(File.Exists(Path.Combine(elsewhere, "keep.txt")));
    }

    [Fact]
    public async Task RestoreWhenGameClosed_WaitsForTheGame()
    {
        Setup();
        this.swap.SwapIn("HOTAS", Log);
        this.gameRunning = true;

        Task waiting = this.swap.RestoreWhenGameClosedAsync(TimeSpan.FromMilliseconds(20), Log, TestContext.Current.CancellationToken);
        await Task.Delay(100, TestContext.Current.CancellationToken);
        Assert.False(waiting.IsCompleted);
        Assert.Equal(OptionsState.Swapped, this.swap.GetState());
        Assert.Contains(this.logged, l => l.Contains("waiting for Elite"));

        this.gameRunning = false;
        await waiting.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal(OptionsState.Normal, this.swap.GetState());
    }

    [Fact]
    public async Task RestoreWhenGameClosed_LeavesANewerSwapAlone()
    {
        Setup();
        this.swap.SwapIn("HOTAS", Log);
        this.gameRunning = true;
        Task waiting = this.swap.RestoreWhenGameClosedAsync(TimeSpan.FromMilliseconds(20), Log, TestContext.Current.CancellationToken);

        // The game closed and the next launch (an auto-restart) swapped again before the wait noticed.
        this.gameRunning = false;
        this.swap.Recover(Log);
        this.swap.SwapIn("HOTAS", Log);
        await waiting.WaitAsync(TimeSpan.FromSeconds(5), TestContext.Current.CancellationToken);

        Assert.Equal(OptionsState.Swapped, this.swap.GetState());
    }

    [Fact]
    public void LoadIntoGame_ReplacesTheGamesBindings_AfterABackup()
    {
        Setup();
        Write(this.swap.GameFolder, "Old.3.0.binds", "only in the game");
        Write(this.swap.GameFolder, "Custom.4.2.binds.backup", "game's backup");
        Write(this.swap.SetFolder("HOTAS"), @"Sub\Extra.binds", "extra");

        string backup = this.swap.LoadIntoGame("HOTAS");

        Assert.Equal("hotas", Read(this.swap.GameFolder, "Custom.4.2.binds"));
        Assert.Equal("extra", Read(this.swap.GameFolder, @"Sub\Extra.binds"));
        Assert.False(File.Exists(Path.Combine(this.swap.GameFolder, "Old.3.0.binds")));
        Assert.Equal("game's backup", Read(this.swap.GameFolder, "Custom.4.2.binds.backup"));
        Assert.Equal(Path.Combine(this.swap.GameBackupsFolder, "20261208-201530"), backup);
        Assert.Equal("game's own", Read(backup, "Custom.4.2.binds"));
        Assert.Equal("only in the game", Read(backup, "Old.3.0.binds"));
        Assert.Equal(OptionsState.Normal, this.swap.GetState());
    }

    [Fact]
    public void LoadIntoGame_KeepsTheNewestTenBackups()
    {
        Setup();
        for (int i = 0; i < OptionsSwap.KeptBackups + 2; i++)
        {
            this.clock = this.clock.AddMinutes(1);
            this.swap.LoadIntoGame("HOTAS");
        }

        Assert.Equal(OptionsSwap.KeptBackups, Directory.GetDirectories(this.swap.GameBackupsFolder).Length);
    }

    [Fact]
    public void LoadIntoGame_RefusedWhileTheGameRunsOrASetIsLinkedIn()
    {
        Setup();
        this.gameRunning = true;
        Assert.Contains("Elite is running", Assert.Throws<IOException>(() => this.swap.LoadIntoGame("HOTAS")).Message);

        this.gameRunning = false;
        this.swap.SwapIn("HOTAS", Log);
        this.gameRunning = true;
        Assert.Throws<IOException>(() => this.swap.LoadIntoGame("HOTAS"));

        this.gameRunning = false;
        Directory.CreateDirectory(Path.Combine(this.ours, "x"));
        Assert.Throws<IOException>(() => this.swap.LoadIntoGame("HOTAS"));
        Assert.Equal("game's own", Read(this.swap.OriginalFolder, "Custom.4.2.binds"));
        Assert.False(Directory.Exists(this.swap.GameBackupsFolder));
    }

    [Fact]
    public void LoadIntoGame_UnknownSetOrNoGameFolder_Throws()
    {
        Assert.Throws<IOException>(() => this.swap.LoadIntoGame("HOTAS"));
        Setup();
        Assert.Throws<IOException>(() => this.swap.LoadIntoGame("Keyboard"));
        Assert.Equal("game's own", Read(this.swap.GameFolder, "Custom.4.2.binds"));
    }

    [Fact]
    public void SameFiles_ComparesOnlyTheGivenPatterns()
    {
        string a = this.temp.Dir("a");
        string b = this.temp.Dir("b");
        Write(a, "x.binds", "1");
        Write(b, "x.binds", "1");
        Write(a, "x.backup", "only in a");
        Write(a, @"sub\y.binds", "2");
        Write(b, @"sub\y.binds", "2");

        Assert.True(OptionsSwap.SameFiles(a, b, OptionsKind.Bindings.ComparedPatterns));

        Write(b, @"sub\y.binds", "3");
        Assert.False(OptionsSwap.SameFiles(a, b, OptionsKind.Bindings.ComparedPatterns));
    }
}
