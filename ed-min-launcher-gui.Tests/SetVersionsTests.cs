using System.Globalization;

namespace ed_min_launcher_gui.Tests;

public sealed class SetVersionsTests : IDisposable
{
    private readonly TempFolder temp = new();
    private readonly List<string> logged = [];
    private DateTime clock = new(2026, 12, 19, 20, 15, 30);

    private readonly OptionsSwap swap;
    private readonly SetVersions versions;

    public SetVersionsTests()
    {
        this.swap = new OptionsSwap(OptionsKind.Bindings, this.temp.Dir("Options"), this.temp.Dir("ours"), () => false, () => this.clock);
        this.versions = new SetVersions(this.swap);
    }

    public void Dispose() => this.temp.Dispose();

    private void Log(string line) => this.logged.Add(line);

    private static void Write(string folder, string name, string text)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.Combine(folder, name))!);
        File.WriteAllText(Path.Combine(folder, name), text);
    }

    private static string Read(string folder, string name) => File.ReadAllText(Path.Combine(folder, name));

    private string Set => this.swap.SetFolder("HOTAS");

    /// <summary>The game's own Bindings and one set, "HOTAS".</summary>
    private void Setup()
    {
        Write(this.swap.GameFolder, "Custom.4.2.binds", "game's own");
        Write(this.swap.GameFolder, "StartPreset.4.start", "Custom");
        Write(Set, "Custom.4.2.binds", "hotas");
        Write(Set, "StartPreset.4.start", "Custom");
    }

    /// <summary>A backup as v0.12.1 and earlier made it: a timestamp folder without version.json.</summary>
    private string OldBackup(string stamp, string binds)
    {
        string folder = Path.Combine(this.swap.BackupsFolder, "HOTAS", stamp);
        Write(folder, "Custom.4.2.binds", binds);
        Write(folder, "StartPreset.4.start", "Custom");
        return folder;
    }

    [Fact]
    public void List_NoBackups_IsEmpty()
    {
        Setup();
        Assert.Empty(this.versions.List("HOTAS"));
        Assert.Empty(this.versions.List("Missing"));
    }

    [Fact]
    public void List_OldBackups_AreChangedInGame_NewestFirst_AndSkipsOtherFolders()
    {
        Setup();
        OldBackup("20261201-100000", "one");
        OldBackup("20261205-100000", "two");
        OldBackup("20261205-100000-2", "two again");
        Directory.CreateDirectory(Path.Combine(this.swap.BackupsFolder, "HOTAS", "not a stamp"));

        IReadOnlyList<SetVersion> list = this.versions.List("HOTAS");

        Assert.Equal(["20261205-100000-2", "20261205-100000", "20261201-100000"], list.Select(v => Path.GetFileName(v.Folder)));
        Assert.All(list, v => Assert.Equal(SetVersionKind.ChangedInGame, v.Kind));
        Assert.Equal(new DateTime(2026, 12, 5, 10, 0, 0), list[0].When);
        Assert.Equal("2026-12-05 10:00", SetVersions.Describe(list[0].When));
    }

    [Fact]
    public void Read_BrokenOrUnknownInfo_IsUnknown()
    {
        string broken = OldBackup("20261201-100000", "one");
        File.WriteAllText(Path.Combine(broken, SetVersions.InfoFile), "{ not json");
        string unknown = OldBackup("20261202-100000", "two");
        File.WriteAllText(Path.Combine(unknown, SetVersions.InfoFile), "{ \"kind\": \"later\", \"note\": \"x\" }");

        Assert.Equal(SetVersionKind.Unknown, SetVersions.Read(broken)!.Kind);
        SetVersion other = SetVersions.Read(unknown)!;
        Assert.Equal(SetVersionKind.Unknown, other.Kind);
        Assert.Equal("", other.Note);
    }

    [Fact]
    public void Save_CopiesTheSet_WithTheNote()
    {
        Setup();
        SetVersion saved = this.versions.Save("HOTAS", "  before HOTAS remap  ");

        Assert.Equal(SetVersionKind.Manual, saved.Kind);
        Assert.Equal("before HOTAS remap", saved.Note);
        Assert.Equal(this.clock, saved.When);
        Assert.Equal("hotas", Read(saved.Folder, "Custom.4.2.binds"));
        Assert.True(this.versions.SameAsSet("HOTAS", saved));
        Assert.Equal(saved, Assert.Single(this.versions.List("HOTAS")));

        // A long note is cut; a second save in the same second gets its own folder.
        SetVersion again = this.versions.Save("HOTAS", new string('n', 100));
        Assert.Equal(SetVersions.MaxNoteLength, again.Note.Length);
        Assert.NotEqual(saved.Folder, again.Folder);
        Assert.Equal(again, this.versions.List("HOTAS")[0]);
    }

    [Fact]
    public void Save_MissingSet_Throws()
    {
        Assert.Throws<IOException>(() => this.versions.Save("HOTAS", ""));
        Assert.False(Directory.Exists(this.versions.Folder("HOTAS")));
    }

    [Fact]
    public void SameAsSet_ComparesBindsAndStartOnly()
    {
        Setup();
        string folder = OldBackup("20261201-100000", "hotas");
        SetVersion version = SetVersions.Read(folder)!;
        Write(Set, "Custom.4.2.binds.backup", "the game's own backup file");
        Assert.True(this.versions.SameAsSet("HOTAS", version));

        Write(Set, "Custom.4.2.binds", "changed");
        Assert.False(this.versions.SameAsSet("HOTAS", version));
    }

    [Fact]
    public void Restore_PutsTheVersionBack_AfterABeforeRestoreCopy_AndCanBeUndone()
    {
        Setup();
        Write(Set, "Extra.4.0.binds", "a preset the old version didn't have");
        Write(Set, "Custom.4.2.binds.backup", "not compared, stays");
        SetVersion old = SetVersions.Read(OldBackup("20261201-100000", "old hotas"))!;
        File.WriteAllText(Path.Combine(old.Folder, "BindingLoadingErrors.log"), "not copied back");

        this.clock = this.clock.AddMinutes(1);
        SetVersion safety = this.versions.Restore("HOTAS", old);

        Assert.Equal("old hotas", Read(Set, "Custom.4.2.binds"));
        Assert.False(File.Exists(Path.Combine(Set, "Extra.4.0.binds")));
        Assert.False(File.Exists(Path.Combine(Set, SetVersions.InfoFile)));
        Assert.False(File.Exists(Path.Combine(Set, "BindingLoadingErrors.log")));
        Assert.Equal("not compared, stays", Read(Set, "Custom.4.2.binds.backup"));

        Assert.Equal(SetVersionKind.BeforeRestore, safety.Kind);
        Assert.Equal("hotas", Read(safety.Folder, "Custom.4.2.binds"));
        Assert.Equal("a preset the old version didn't have", Read(safety.Folder, "Extra.4.0.binds"));
        Assert.Equal([safety, old], this.versions.List("HOTAS"));
        Assert.True(this.versions.SameAsSet("HOTAS", old));

        // Restoring the "Before restore" version undoes it.
        this.clock = this.clock.AddMinutes(1);
        this.versions.Restore("HOTAS", safety);
        Assert.Equal("hotas", Read(Set, "Custom.4.2.binds"));
        Assert.Equal("a preset the old version didn't have", Read(Set, "Extra.4.0.binds"));
        Assert.Equal(3, this.versions.List("HOTAS").Count);
    }

    [Fact]
    public void Restore_TheOldestOfTenAutomatic_KeepsIt()
    {
        Setup();
        for (int i = 0; i < OptionsSwap.KeptBackups; i++)
        {
            OldBackup($"202612{10 + i:00}-100000", "old " + i);
        }

        SetVersion oldest = this.versions.List("HOTAS")[^1];
        SetVersion safety = this.versions.Restore("HOTAS", oldest);

        IReadOnlyList<SetVersion> list = this.versions.List("HOTAS");
        Assert.Contains(oldest, list);
        Assert.Contains(safety, list);
        Assert.Equal("old 0", Read(Set, "Custom.4.2.binds"));
    }

    [Fact]
    public void Restore_AVersionWithoutBindsFiles_IsRefused()
    {
        Setup();
        string empty = Path.Combine(this.swap.BackupsFolder, "HOTAS", "20261201-100000");
        Write(empty, SetVersions.InfoFile, "{ \"kind\": \"manual\", \"note\": \"\" }");

        Assert.Throws<IOException>(() => this.versions.Restore("HOTAS", SetVersions.Read(empty)!));
        Assert.Equal("hotas", Read(Set, "Custom.4.2.binds"));
        Assert.Single(this.versions.List("HOTAS"));
    }

    [Fact]
    public void Save_WhileTheSetIsLinkedIn_IsRefused()
    {
        Setup();
        Assert.True(this.swap.SwapIn("HOTAS", Log));

        Assert.Throws<IOException>(() => this.versions.Save("HOTAS", ""));
        Assert.Empty(this.versions.List("HOTAS"));
    }

    [Fact]
    public void Restore_AVersionSameAsNow_CopiesNothing()
    {
        Setup();
        SetVersion same = SetVersions.Read(OldBackup("20261201-100000", "hotas"))!;

        Assert.Equal(same, this.versions.Restore("HOTAS", same));
        Assert.Equal([same], this.versions.List("HOTAS"));
    }

    [Fact]
    public void Restore_WhileTheSetIsLinkedIn_IsRefused_AndChangesNothing()
    {
        Setup();
        SetVersion old = SetVersions.Read(OldBackup("20261201-100000", "old hotas"))!;
        Assert.True(this.swap.SwapIn("HOTAS", Log));

        IOException e = Assert.Throws<IOException>(() => this.versions.Restore("HOTAS", old));

        Assert.Contains("in use for a launch", e.Message);
        Assert.Equal("hotas", Read(Set, "Custom.4.2.binds"));
        // The running launch's snapshot isn't listed.
        Assert.Equal([old], this.versions.List("HOTAS"));
    }

    [Fact]
    public void Restore_AVersionOfAnotherSet_IsRefused()
    {
        Setup();
        Write(this.swap.SetFolder("Pad"), "Custom.4.2.binds", "pad");
        string other = Path.Combine(this.swap.BackupsFolder, "Pad", "20261201-100000");
        Write(other, "Custom.4.2.binds", "pad old");

        Assert.Throws<IOException>(() => this.versions.Restore("HOTAS", SetVersions.Read(other)!));
        Assert.Equal("hotas", Read(Set, "Custom.4.2.binds"));
        Assert.Empty(this.versions.List("HOTAS"));
    }

    [Fact]
    public void Prune_KeepsTenAutomatic_AndEveryManualVersion()
    {
        Setup();
        SetVersion manual = this.versions.Save("HOTAS", "keep me");
        for (int i = 0; i < OptionsSwap.KeptBackups + 3; i++)
        {
            OldBackup($"202612{10 + i:00}-100000", "old " + i);
        }

        SetVersions.Prune(this.swap, "HOTAS");

        IReadOnlyList<SetVersion> list = this.versions.List("HOTAS");
        Assert.Equal(OptionsSwap.KeptBackups, list.Count(v => v.Kind != SetVersionKind.Manual));
        Assert.Contains(manual, list);
        // The oldest three automatic ones went.
        Assert.DoesNotContain(list, v => v.When.Day is 10 or 11 or 12);
    }

    [Fact]
    public void Prune_KeepsAManualVersion_WhoseInfoIsLocked()
    {
        Setup();
        this.clock = new DateTime(2026, 12, 1, 9, 0, 0);
        SetVersion manual = this.versions.Save("HOTAS", "keep me");   // older than every automatic one below
        for (int i = 0; i < OptionsSwap.KeptBackups + 1; i++)
        {
            OldBackup($"202612{10 + i:00}-100000", "old " + i);
        }

        // As a virus scanner or backup program does for a moment.
        using (new FileStream(Path.Combine(manual.Folder, SetVersions.InfoFile), FileMode.Open, FileAccess.Read, FileShare.None))
        {
            SetVersions.Prune(this.swap, "HOTAS");
        }

        Assert.Contains(manual, this.versions.List("HOTAS"));
        Assert.Equal(OptionsSwap.KeptBackups + 1, this.versions.List("HOTAS").Count);
    }

    [Fact]
    public void Prune_OldBuddhistYearFolders_CountAsTheirRealDate()
    {
        Setup();
        for (int i = 0; i < OptionsSwap.KeptBackups; i++)
        {
            OldBackup($"256911{10 + i:00}-100000", "old " + i);   // November 2026, as a Thai Windows named it
        }

        string added = OldBackup("20261219-100000", "new");
        SetVersions.Prune(this.swap, "HOTAS");

        IReadOnlyList<SetVersion> list = this.versions.List("HOTAS");
        Assert.Equal(added, list[0].Folder);
        Assert.Equal(OptionsSwap.KeptBackups, list.Count);
        Assert.Equal(new DateTime(2026, 11, 19, 10, 0, 0), list[1].When);
        Assert.DoesNotContain(list, v => v.When.Day == 10);   // the oldest went
    }

    [Theory]
    [InlineData("th-TH")]   // Buddhist calendar: 2569
    [InlineData("ar-SA")]   // Umm al-Qura calendar
    public void Snapshots_HaveGregorianTimestamps_InEveryCulture(string culture)
    {
        CultureInfo before = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(culture);
            Setup();
            Assert.True(this.swap.SwapIn("HOTAS", Log));

            Assert.Equal("20261219-201530", Path.GetFileName(this.swap.ReadState()!.Snapshot));
            Assert.Equal(this.clock, SetVersions.Read(this.swap.ReadState()!.Snapshot)!.When);
        }
        finally
        {
            CultureInfo.CurrentCulture = before;
        }
    }

    [Fact]
    public async Task ChangedInGame_PrunesWithoutTouchingManualVersions()
    {
        Setup();
        Write(this.swap.GameFolder, "Custom.4.2.binds", "game's own");
        for (int i = 0; i < 12; i++)
        {
            this.clock = this.clock.AddMinutes(1);
            this.versions.Save("HOTAS", "manual " + i);
        }

        for (int i = 0; i < OptionsSwap.KeptBackups + 1; i++)
        {
            this.clock = this.clock.AddMinutes(1);
            Assert.True(this.swap.SwapIn("HOTAS", Log));
            Write(this.swap.GameFolder, "Custom.4.2.binds", "changed in game " + i);
            await this.swap.RestoreWhenGameClosedAsync(TimeSpan.Zero, Log, CancellationToken.None);
        }

        IReadOnlyList<SetVersion> list = this.versions.List("HOTAS");
        Assert.Equal(12, list.Count(v => v.Kind == SetVersionKind.Manual));
        Assert.Equal(OptionsSwap.KeptBackups, list.Count(v => v.Kind == SetVersionKind.ChangedInGame));
    }

    [Fact]
    public void Delete_RemovesTheVersion_AndRefusesOthers()
    {
        Setup();
        SetVersion saved = this.versions.Save("HOTAS", "");
        this.versions.Delete("HOTAS", saved);
        Assert.Empty(this.versions.List("HOTAS"));
        Assert.True(Directory.Exists(Set));

        Assert.Throws<IOException>(() => this.versions.Delete("HOTAS", saved with { Folder = Set }));
        Assert.True(Directory.Exists(Set));

        // The running launch's snapshot can't be deleted.
        Assert.True(this.swap.SwapIn("HOTAS", Log));
        string snapshot = this.swap.ReadState()!.Snapshot;
        Assert.Throws<IOException>(() => this.versions.Delete("HOTAS", SetVersions.Read(snapshot)!));
        Assert.True(Directory.Exists(snapshot));
    }
}
