namespace ed_min_launcher_gui.Tests;

/// <summary>Fake folders in a temp folder; never the real machine's.</summary>
public sealed class KnownAppsTests : IDisposable
{
    private readonly TempFolder dir = new();

    public void Dispose() => dir.Dispose();

    private static readonly KnownAppFolders Folders = new(@"C:\Users\u\AppData\Local", @"C:\Users\u\AppData\Roaming",
        @"C:\Program Files", @"C:\Program Files (x86)", [@"C:\Steam", @"D:\SteamLibrary"]);

    private static KnownApp App(string id, params string[] paths) => new() { Id = id, Name = id.ToUpperInvariant(), Paths = paths };

    private string MakeExe(string relative)
    {
        string path = Path.Combine(dir.Path, relative);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, "");
        return path;
    }

    // --- The shipped file ---

    [Fact]
    public void ShippedFile_LoadsWithoutProblems_AndHasEdup()
    {
        KnownAppsList list = KnownApps.Load(Path.Combine(AppContext.BaseDirectory, KnownApps.FileName));

        Assert.Null(list.Problem);
        KnownApp edup = Assert.Single(list.Apps, a => a.Id == "ed-up");
        CompanionApp app = new DetectedApp(edup, @"C:\L\ed-up-launcher.exe").ToCompanion();
        Assert.Equal("ED-UP update", app.Name);
        Assert.Equal(@"C:\L\ed-up-launcher.exe", app.Path);
        Assert.Equal("--update --install --dir \"{productDir}\"", app.Args);
        Assert.True(app.IsPreLaunch);
        Assert.True(app.DefaultOn);
        Assert.True(app.KillOnQuit);
    }

    [Fact]
    public void ShippedEdup_PrefersEdup_OverEdvr()
    {
        KnownApp edup = KnownApps.Load(Path.Combine(AppContext.BaseDirectory, KnownApps.FileName)).Apps.Single(a => a.Id == "ed-up");
        var folders = Folders with { LocalAppData = dir.Path };
        MakeExe(@"EDVR\launcher\ed-up-launcher.exe");

        Assert.Equal(Path.Combine(dir.Path, @"EDVR\launcher\ed-up-launcher.exe"), KnownApps.Detect([edup], folders, File.Exists).Single().Path);

        string preferred = MakeExe(@"EDUP\launcher\ed-up-launcher.exe");
        Assert.Equal(preferred, KnownApps.Detect([edup], folders, File.Exists).Single().Path);
    }

    // --- Load and Parse ---

    [Fact]
    public void Load_MissingFile_GivesNoAppsAndAProblem()
    {
        KnownAppsList list = KnownApps.Load(dir.File("known-apps.json"));

        Assert.Empty(list.Apps);
        Assert.Contains("missing", list.Problem);
    }

    [Theory]
    [InlineData("{ not json")]
    [InlineData("[]")]
    [InlineData("null")]
    public void Parse_BrokenFile_GivesNoAppsAndAProblem(string text)
    {
        KnownAppsList list = KnownApps.Parse(text);

        Assert.Empty(list.Apps);
        Assert.NotNull(list.Problem);
    }

    [Fact]
    public void Parse_NewerFormat_IsRefused()
    {
        KnownAppsList list = KnownApps.Parse("""{ "version": 2, "apps": [ { "id": "a", "name": "A", "paths": ["C:\\a.exe"] } ] }""");

        Assert.Empty(list.Apps);
        Assert.Contains("newer launcher", list.Problem);
    }

    [Fact]
    public void Parse_SkipsIncompleteEntries_AndNamesThem()
    {
        KnownAppsList list = KnownApps.Parse("""
            { "version": 1, "apps": [
              { "id": "ok", "name": "OK", "paths": ["C:\\ok.exe"] },
              { "id": "nopath", "name": "No path", "paths": [] },
              { "name": "No id", "paths": ["C:\\x.exe"] },
              null,
              // comments and trailing commas are fine
              { "id": "ok2", "name": "OK 2", "paths": ["", "C:\\ok2.exe"], },
            ] }
            """);

        Assert.Equal(["ok", "ok2"], list.Apps.Select(a => a.Id));
        Assert.Equal("known-apps.json: skipped entries without an id, name or path: nopath, #3, #4.", list.Problem);
    }

    [Fact]
    public void Parse_JsonNulls_AreMissingValues_NotACrash()
    {
        KnownAppsList list = KnownApps.Parse("""
            { "version": 1, "apps": [
              { "id": null, "name": "No id", "paths": ["C:\\x.exe"] },
              { "id": "noname", "name": null, "paths": ["C:\\x.exe"] },
              { "id": "nopaths", "name": "No paths", "paths": null },
              { "id": "nullpath", "name": "Null path", "paths": [null] },
              { "id": "ok", "name": "OK", "paths": [null, "C:\\ok.exe"], "args": null, "mode": null },
            ] }
            """);

        KnownApp ok = Assert.Single(list.Apps);
        Assert.Equal(["C:\\ok.exe"], ok.Paths);
        CompanionApp companion = new DetectedApp(ok, @"C:\ok.exe").ToCompanion();
        Assert.Equal("", companion.Args);
        Assert.Equal(new CompanionApp().Mode, companion.Mode);
        Assert.Equal("known-apps.json: skipped entries without an id, name or path: #1, noname, nopaths, nullpath.", list.Problem);
    }

    [Fact]
    public void Parse_Defaults_MatchANewCompanionApp()
    {
        KnownApp app = KnownApps.Parse("""{ "version": 1, "apps": [ { "id": "a", "name": "A", "paths": ["C:\\a.exe"] } ] }""").Apps.Single();
        CompanionApp companion = new DetectedApp(app, @"C:\a.exe").ToCompanion();
        CompanionApp blank = new();

        Assert.Equal(blank.Mode, companion.Mode);
        Assert.Equal(blank.KillOnQuit, companion.KillOnQuit);
        Assert.Equal(blank.DefaultOn, companion.DefaultOn);
        Assert.Equal("", companion.Args);
    }

    // --- Expand ---

    [Theory]
    [InlineData(@"{localAppData}\EDUP\x.exe", @"C:\Users\u\AppData\Local\EDUP\x.exe")]
    [InlineData(@"{LOCALAPPDATA}\EDUP\x.exe", @"C:\Users\u\AppData\Local\EDUP\x.exe")]
    [InlineData(@"{appData}\x.exe", @"C:\Users\u\AppData\Roaming\x.exe")]
    [InlineData(@"{programFiles}\EDMC\x.exe", @"C:\Program Files\EDMC\x.exe")]
    [InlineData(@"{programFilesX86}\EDMC\x.exe", @"C:\Program Files (x86)\EDMC\x.exe")]
    [InlineData(@"C:\Tools\x.exe", @"C:\Tools\x.exe")]
    [InlineData(@"C:\Tools\..\x.exe", @"C:\x.exe")]
    public void Expand_ReplacesTokens(string pattern, string expected)
    {
        Assert.Equal([expected], KnownApps.Expand(pattern, Folders));
    }

    [Fact]
    public void Expand_SteamLibraries_GivesOnePathPerLibrary()
    {
        Assert.Equal([@"C:\Steam\steamapps\common\VoiceAttack\VoiceAttack.exe", @"D:\SteamLibrary\steamapps\common\VoiceAttack\VoiceAttack.exe"],
            KnownApps.Expand(@"{steamLibraries}\VoiceAttack\VoiceAttack.exe", Folders));
        Assert.Empty(KnownApps.Expand(@"{steamLibraries}\VoiceAttack\VoiceAttack.exe", Folders with { SteamLibraries = [] }));
    }

    [Theory]
    [InlineData(@"{unknown}\x.exe")]
    [InlineData(@"relative\x.exe")]
    [InlineData(@"x.exe")]
    [InlineData("")]
    [InlineData("   ")]
    public void Expand_UnknownTokensAndRelativePaths_GiveNothing(string pattern)
    {
        Assert.Empty(KnownApps.Expand(pattern, Folders));
    }

    [Fact]
    public void Expand_TokenForAnUnknownFolder_GivesNothing()
    {
        Assert.Empty(KnownApps.Expand(@"{programFilesX86}\x.exe", Folders with { ProgramFilesX86 = "" }));
    }

    // --- Detect ---

    [Fact]
    public void Detect_TakesTheFirstPathThatExists_AndLeavesOutAppsNotFound()
    {
        var folders = Folders with { LocalAppData = dir.Path, AppData = dir.Path };
        string second = MakeExe(@"B\b.exe");
        KnownApp[] apps =
        [
            App("a", @"{localAppData}\A\missing.exe", @"{appData}\B\b.exe"),
            App("c", @"{localAppData}\C\c.exe"),
        ];

        DetectedApp found = Assert.Single(KnownApps.Detect(apps, folders, File.Exists));

        Assert.Equal("a", found.App.Id);
        Assert.Equal(second, found.Path);
    }

    [Fact]
    public void Detect_AnExistsCheckThatThrows_CountsAsNotFound()
    {
        Assert.Empty(KnownApps.Detect([App("a", @"C:\a.exe")], Folders, _ => throw new UnauthorizedAccessException()));
    }

    [Fact]
    public void NotAdded_LeavesOutAppsAlreadyInTheList()
    {
        DetectedApp a = new(App("a", @"C:\a.exe"), @"C:\A\a.exe");
        DetectedApp b = new(App("b", @"C:\b.exe"), @"C:\B\b.exe");
        CompanionApp[] companions = [new() { Id = 1, Name = "A", Path = @"c:\a\A.EXE" }];

        Assert.Equal([b], KnownApps.NotAdded([a, b], companions));
    }

    // --- Uninstall entries (v0.9.1) ---

    private static KnownApp Rule(string id, string name, string exe, params string[] paths) =>
        App(id, paths) with { Uninstall = new KnownAppUninstall { Name = name, Exe = exe } };

    [Theory]
    [InlineData("EDDiscovery", "EDDiscovery", true)]
    [InlineData("EDDiscovery 19.1.2", "EDDiscovery", true)]
    [InlineData("eddiscovery 19.1.2", "EDDiscovery", true)]
    [InlineData("Elite Observatory version 1.5.1.1350", "Elite Observatory", true)]
    [InlineData("  EDDI  ", "EDDI", true)]
    [InlineData("EDDiscovery 19.1.2", "EDDI", false)]
    [InlineData("EDDI-Plugin", "EDDI", false)]
    [InlineData("My EDDI", "EDDI", false)]
    [InlineData("", "EDDI", false)]
    [InlineData("EDDI", "", false)]
    public void NameMatches_IsTheNameOrItsStartBeforeASpace(string displayName, string rule, bool expected)
    {
        Assert.Equal(expected, KnownApps.NameMatches(displayName, rule));
    }

    [Theory]
    [InlineData(@"C:\Apps\EDMC\", null, @"C:\Apps\EDMC\")]
    [InlineData("\"C:\\Apps\\EDMC\"", null, @"C:\Apps\EDMC")]
    [InlineData("", @"C:\Apps\EDMC\EDMarketConnector.exe", @"C:\Apps\EDMC")]
    [InlineData(null, "\"C:\\Apps\\EDMC\\EDMarketConnector.exe\",0", @"C:\Apps\EDMC")]
    [InlineData("relative\\folder", @"C:\Apps\EDMC\x.exe,1", @"C:\Apps\EDMC")]
    [InlineData("junk<>|", null, null)]
    [InlineData(@"\\nas\apps\EDMC", null, null)]
    [InlineData(null, @"\\nas\apps\EDMC\EDMarketConnector.exe", null)]
    [InlineData(null, "x.exe", null)]
    [InlineData(null, null, null)]
    public void InstallFolder_UsesTheLocation_ElseTheIconsFolder(string? location, string? icon, string? expected)
    {
        Assert.Equal(expected, KnownApps.InstallFolder(new UninstallEntry("App", location, icon)));
    }

    [Fact]
    public void Detect_PrefersTheUninstallEntry_OverThePaths()
    {
        string chosen = MakeExe(@"Chosen\EDMC\EDMarketConnector.exe");
        string usual = MakeExe(@"Usual\EDMC\EDMarketConnector.exe");
        KnownApp edmc = Rule("edmc", "EDMarketConnector", "EDMarketConnector.exe", usual);
        UninstallEntry[] entries = [new("Something else", Path.Combine(dir.Path, "Usual"), null), new("EDMarketConnector 6.1.2", Path.Combine(dir.Path, @"Chosen\EDMC"), null)];

        DetectedApp found = Assert.Single(KnownApps.Detect([edmc], Folders, entries, File.Exists));

        Assert.Equal(chosen, found.Path);
        Assert.Equal([chosen, usual], found.Candidates);
    }

    [Fact]
    public void Detect_ExeInASubfolder_AndPathsWhenTheEntryIsStale()
    {
        string odmh = MakeExe(@"ODMH Launcher\program\ODMH.exe");
        KnownApp app = Rule("odmh", "ODMH", @"program\ODMH.exe");

        Assert.Equal(odmh, Assert.Single(KnownApps.Detect([app], Folders, [new("ODMH", Path.Combine(dir.Path, "ODMH Launcher"), null)], File.Exists)).Path);

        // The entry points at a folder without the exe: the paths still count.
        KnownApp withPath = app with { Paths = [odmh] };
        Assert.Equal(odmh, Assert.Single(KnownApps.Detect([withPath], Folders, [new("ODMH", Path.Combine(dir.Path, "Gone"), null)], File.Exists)).Path);
        Assert.Empty(KnownApps.Detect([app], Folders, [new("ODMH", Path.Combine(dir.Path, "Gone"), null)], File.Exists));
    }

    [Fact]
    public void Candidates_AnExeThatLeavesTheFolder_IsIgnored()
    {
        KnownApp app = Rule("a", "A", @"..\..\Windows\x.exe");

        Assert.Empty(KnownApps.Candidates(app, Folders, [new("A", @"C:\Apps\A", null)]));
        Assert.Empty(KnownApps.Candidates(Rule("b", "B", @"C:\Windows\x.exe"), Folders, [new("B", @"C:\Apps\B", null)]));
    }

    [Fact]
    public void Expand_SystemDrive()
    {
        Assert.Equal([@"C:\EDCoPilot\LaunchEDCoPilot.exe"], KnownApps.Expand(@"{systemDrive}\EDCoPilot\LaunchEDCoPilot.exe", Folders with { SystemDrive = @"C:\" }));
        Assert.Empty(KnownApps.Expand(@"{systemDrive}\EDCoPilot\LaunchEDCoPilot.exe", Folders));
    }

    [Fact]
    public void Parse_UninstallRule_IsOptional_AndNullSafe()
    {
        KnownAppsList list = KnownApps.Parse("""
            { "version": 1, "apps": [
              { "id": "rule-only", "name": "Rule only", "uninstall": { "name": " A ", "exe": "a.exe" } },
              { "id": "broken-rule", "name": "Broken rule", "uninstall": { "name": null, "exe": "b.exe" }, "paths": ["C:\\b.exe"] },
              { "id": "nothing", "name": "Nothing", "uninstall": { "name": "C", "exe": "" } },
              { "id": "null-rule", "name": "Null rule", "uninstall": null, "paths": ["C:\\d.exe"] },
            ] }
            """);

        Assert.Equal(["rule-only", "broken-rule", "null-rule"], list.Apps.Select(a => a.Id));
        Assert.Equal(new KnownAppUninstall { Name = "A", Exe = "a.exe" }, list.Apps[0].Uninstall);
        Assert.Empty(list.Apps[0].Paths);
        Assert.Null(list.Apps[1].Uninstall);
        Assert.Equal("known-apps.json: skipped entries without an id, name or path: nothing.", list.Problem);
    }

    [Fact]
    public void NotAdded_AnAppAddedFromAnotherCandidate_CountsAsAdded()
    {
        DetectedApp odmh = new(App("odmh"), @"C:\ODMH\launcher.exe", [@"C:\ODMH\launcher.exe", @"C:\ODMH\program\odmh.exe"]);
        CompanionApp[] companions = [new() { Id = 1, Name = "ODMH", Path = @"C:\ODMH\Program\ODMH.exe" }];

        Assert.Empty(KnownApps.NotAdded([odmh], companions));
    }

    // --- The shipped list (v0.9.1) ---

    [Fact]
    public void ShippedFile_HasTheTenApps_WithUniqueIds()
    {
        KnownAppsList list = KnownApps.Load(Path.Combine(AppContext.BaseDirectory, KnownApps.FileName));

        Assert.Null(list.Problem);
        Assert.Equal(["ed-up", "edmc", "eddiscovery", "odmh", "edhm-ui", "observatory", "edcopilot", "elite-intel", "exploration-buddy", "eddi"], list.Apps.Select(a => a.Id));
        Assert.All(list.Apps, a => Assert.NotEmpty(a.Paths));
        Assert.All(list.Apps.Where(a => a.Id != "ed-up"), a =>
        {
            Assert.NotNull(a.Uninstall);
            Assert.Equal(CompanionApp.ParallelMode, a.Mode);
            Assert.False(a.DefaultOn);
            Assert.True(a.KillOnQuit);
            Assert.Equal("", a.Args);
        });
    }

    [Fact]
    public void ShippedFile_StartsOdysseyMaterialsHelperThroughItsLauncher_AndKnowsItsProgramExe()
    {
        // The launcher updates it (v0.14); the program exe, listed until then, still counts as already added.
        KnownApp odmh = KnownApps.Load(Path.Combine(AppContext.BaseDirectory, KnownApps.FileName)).Apps.Single(a => a.Id == "odmh");
        var folders = Folders with { LocalAppData = @"C:\Local" };
        const string launcher = @"C:\Local\Elite Dangerous Odyssey Materials Helper Launcher\Elite Dangerous Odyssey Materials Helper Launcher.exe";
        const string program = @"C:\Local\Elite Dangerous Odyssey Materials Helper Launcher\program\Elite Dangerous Odyssey Materials Helper.exe";

        DetectedApp found = Assert.Single(KnownApps.Detect([odmh], folders, _ => true));

        Assert.Equal(launcher, found.Path);
        Assert.Empty(KnownApps.NotAdded([found], [new CompanionApp { Id = 1, Name = "ODMH", Path = program }]));

        // The same in a folder the user chose.
        UninstallEntry entry = new("Elite Dangerous Odyssey Materials Helper", @"D:\Tools\ODMH", null);
        found = Assert.Single(KnownApps.Detect([odmh], folders, [entry], p => p.StartsWith(@"D:\", StringComparison.Ordinal)));
        Assert.Equal(@"D:\Tools\ODMH\Elite Dangerous Odyssey Materials Helper Launcher.exe", found.Path);
        const string customProgram = @"D:\Tools\ODMH\program\Elite Dangerous Odyssey Materials Helper.exe";
        Assert.Empty(KnownApps.NotAdded([found], [new CompanionApp { Id = 1, Name = "ODMH", Path = customProgram }]));
        Assert.Equal(customProgram, KnownApps.ProgramExe(found.Path, [odmh]));
    }

    [Theory]
    [InlineData(@"D:\x\LAUNCHER.exe", @"D:\x\bin\app.exe")]
    [InlineData(@"D:\x\stub.exe", @"D:\x\bin\app.exe")]
    [InlineData(@"D:\x\bin\app.exe", null)]
    [InlineData(@"D:\x\other.exe", null)]
    [InlineData("", null)]
    public void ProgramExe_OnlyForAKnownLauncher(string path, string? expected)
    {
        KnownApp app = App("a", @"{localAppData}\a\launcher.exe", @"{localAppData}\a\bin\app.exe") with
        {
            Uninstall = new() { Name = "A", Exe = "stub.exe" },
            Program = @"bin\app.exe",
        };

        Assert.Equal(expected, KnownApps.ProgramExe(path, [App("none", @"C:\n\none.exe"), app]));
        Assert.Null(KnownApps.ProgramExe(@"D:\x\launcher.exe", [app with { Program = @"..\out.exe" }]));
    }

    [Fact]
    public void ShippedFile_FindsEachApp_ByItsUninstallEntry_AndItsPaths()
    {
        KnownAppsList list = KnownApps.Load(Path.Combine(AppContext.BaseDirectory, KnownApps.FileName));
        var folders = new KnownAppFolders(Path.Combine(dir.Path, "Local"), Path.Combine(dir.Path, "Roaming"), Path.Combine(dir.Path, "PF"), Path.Combine(dir.Path, "PF86"), [])
        {
            SystemDrive = Path.Combine(dir.Path, "Drive"),
        };

        foreach (KnownApp app in list.Apps.Where(a => a.Uninstall != null))
        {
            // Every app is found at its first path...
            string expanded = KnownApps.Expand(app.Paths[0], folders).Single();
            Assert.StartsWith(dir.Path, expanded);
            Assert.Equal(app.Id, Assert.Single(KnownApps.Detect([app], folders, [], p => p == expanded)).App.Id);

            // ...and through an uninstall entry for a folder the user chose.
            UninstallEntry entry = new(app.Uninstall!.Name + " 1.2.3", @"D:\Games\" + app.Id, null);
            string viaEntry = Path.Combine(@"D:\Games\" + app.Id, app.Uninstall.Exe);
            Assert.Equal(viaEntry, Assert.Single(KnownApps.Detect([app], folders, [entry], p => p == viaEntry)).Path);
        }
    }
}
