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
}
