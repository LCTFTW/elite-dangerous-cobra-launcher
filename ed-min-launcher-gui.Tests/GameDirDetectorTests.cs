namespace ed_min_launcher_gui.Tests;

/// <summary>Fake Steam, Epic and Frontier installs in a temp folder. Never looks at the real registry or Program Files.</summary>
public sealed class GameDirDetectorTests : IDisposable
{
    private readonly TempFolder dir = new();
    private readonly string steamRoot;
    private readonly string programData;
    private readonly string programFilesX86;

    public GameDirDetectorTests()
    {
        steamRoot = dir.Dir("Steam");
        programData = dir.Dir("ProgramData");
        programFilesX86 = dir.Dir("ProgramFilesX86");
    }

    public void Dispose() => dir.Dispose();

    private string? Detect(params string?[] steamRoots) => GameDirDetector.Detect(steamRoots, programData, programFilesX86);

    private static string Escape(string path) => path.Replace(@"\", @"\\");

    private static void WriteManifest(string library, string? installDir)
    {
        Directory.CreateDirectory(Path.Combine(library, "steamapps"));
        string installLine = installDir is null ? "" : $"\t\"installdir\"\t\t\"{installDir}\"\n";
        File.WriteAllText(Path.Combine(library, "steamapps", "appmanifest_359320.acf"),
            "\"AppState\"\n{\n\t\"appid\"\t\t\"359320\"\n\t\"name\"\t\t\"Elite Dangerous\"\n" + installLine + "}\n");
    }

    private static string MakeGameDir(string library, string installDir)
    {
        string game = Path.Combine(library, "steamapps", "common", installDir);
        Directory.CreateDirectory(game);
        return game;
    }

    private void WriteLibraryFolders(string text)
    {
        Directory.CreateDirectory(Path.Combine(steamRoot, "steamapps"));
        File.WriteAllText(Path.Combine(steamRoot, "steamapps", "libraryfolders.vdf"), text);
    }

    [Fact]
    public void NothingInstalled_ReturnsNull()
    {
        Assert.Null(Detect(steamRoot));
    }

    [Fact]
    public void NoSteamRoot_ReturnsNull()
    {
        Assert.Null(Detect(null, "", "   ", Path.Combine(dir.Path, "missing")));
    }

    [Fact]
    public void Steam_GameInRoot_WithInstallDir()
    {
        WriteManifest(steamRoot, "Elite Dangerous Custom");
        string game = MakeGameDir(steamRoot, "Elite Dangerous Custom");

        Assert.Equal(game, Detect(steamRoot));
    }

    [Fact]
    public void Steam_ManifestWithoutInstallDir_UsesDefaultFolderName()
    {
        WriteManifest(steamRoot, null);
        string game = MakeGameDir(steamRoot, "Elite Dangerous");

        Assert.Equal(game, Detect(steamRoot));
    }

    [Fact]
    public void Steam_ManifestButNoGameFolder_IsSkipped()
    {
        WriteManifest(steamRoot, "Elite Dangerous");

        Assert.Null(Detect(steamRoot));
    }

    [Fact]
    public void Steam_NewLibraryFoldersFormat()
    {
        string library = dir.Dir("SteamLibrary");
        WriteLibraryFolders($$"""
            "libraryfolders"
            {
            	"0"
            	{
            		"path"		"{{Escape(steamRoot)}}"
            		"apps" { "228980" "1" }
            	}
            	"1"
            	{
            		"path"		"{{Escape(library)}}"
            		"apps" { "359320" "1" }
            	}
            }
            """);
        WriteManifest(library, "Elite Dangerous");
        string game = MakeGameDir(library, "Elite Dangerous");

        Assert.Equal(game, Detect(steamRoot));
    }

    [Fact]
    public void Steam_OldLibraryFoldersFormat()
    {
        string library = dir.Dir("OldLibrary");
        WriteLibraryFolders($$"""
            "LibraryFolders"
            {
            	"TimeNextStatsReport"		"1700000000"
            	"ContentStatsID"		"-123"
            	"1"		"{{Escape(library)}}"
            }
            """);
        WriteManifest(library, "Elite Dangerous");
        string game = MakeGameDir(library, "Elite Dangerous");

        Assert.Equal(game, Detect(steamRoot));
    }

    [Fact]
    public void Steam_RootWithForwardSlashes_IsNormalised()
    {
        WriteManifest(steamRoot, "Elite Dangerous");
        string game = MakeGameDir(steamRoot, "Elite Dangerous");

        Assert.Equal(game, Detect(steamRoot.Replace('\\', '/')));
    }

    [Fact]
    public void Steam_FirstExistingRootWins()
    {
        WriteManifest(steamRoot, "Elite Dangerous");
        string game = MakeGameDir(steamRoot, "Elite Dangerous");

        Assert.Equal(game, Detect(null, Path.Combine(dir.Path, "missing"), steamRoot));
    }

    [Fact]
    public void Steam_MalformedLibraryFolders_StillChecksRoot()
    {
        WriteLibraryFolders("\"libraryfolders\" { \"0\" { \"path\" ");
        WriteManifest(steamRoot, "Elite Dangerous");
        string game = MakeGameDir(steamRoot, "Elite Dangerous");

        Assert.Equal(game, Detect(steamRoot));
    }

    [Fact]
    public void Epic_ItemManifest()
    {
        string game = dir.Dir(@"Epic Games\EliteDangerous");
        WriteEpicItem("a.item", "Elite Dangerous", game, incomplete: false);

        Assert.Equal(game, Detect(steamRoot));
    }

    [Fact]
    public void Epic_OtherGameOrIncompleteInstall_IsSkipped()
    {
        string other = dir.Dir(@"Epic Games\Other");
        string game = dir.Dir(@"Epic Games\EliteDangerous");
        WriteEpicItem("a.item", "Some Other Game", other, incomplete: false);
        WriteEpicItem("b.item", "Elite Dangerous", game, incomplete: true);

        Assert.Null(Detect(steamRoot));
    }

    [Fact]
    public void Frontier_DefaultPath()
    {
        string game = dir.Dir(@"ProgramFilesX86\Frontier\EDLaunch");

        Assert.Equal(game, Detect(steamRoot));
    }

    [Fact]
    public void Steam_BeatsEpic_BeatsFrontier()
    {
        dir.Dir(@"ProgramFilesX86\Frontier\EDLaunch");
        string epicGame = dir.Dir(@"Epic Games\EliteDangerous");
        WriteEpicItem("a.item", "Elite Dangerous", epicGame, incomplete: false);

        Assert.Equal(epicGame, Detect(steamRoot));

        WriteManifest(steamRoot, "Elite Dangerous");
        string steamGame = MakeGameDir(steamRoot, "Elite Dangerous");

        Assert.Equal(steamGame, Detect(steamRoot));
    }

    private void WriteEpicItem(string fileName, string displayName, string location, bool incomplete)
    {
        string manifests = Path.Combine(programData, "Epic", "EpicGamesLauncher", "Data", "Manifests");
        Directory.CreateDirectory(manifests);
        File.WriteAllText(Path.Combine(manifests, fileName), $$"""
            {
              "FormatVersion": 0,
              "bIsIncompleteInstall": {{(incomplete ? "true" : "false")}},
              "DisplayName": "{{displayName}}",
              "InstallLocation": "{{Escape(location)}}",
            }
            """);
    }
}
