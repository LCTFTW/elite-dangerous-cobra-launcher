namespace ed_min_launcher_gui.Tests;

/// <summary>The first-start setup's logic (<see cref="FirstStartSetup"/>), on temp folders only.</summary>
public sealed class SetupWizardTests : IDisposable
{
    private readonly TempFolder temp = new();

    public void Dispose() => this.temp.Dispose();

    [Fact]
    public void IsFirstStart_OnlyWithNoSettingsFileAtAll()
    {
        string folder = this.temp.Dir("data");
        Assert.True(FirstStartSetup.IsFirstStart(folder));
        Assert.True(FirstStartSetup.IsFirstStart(Path.Combine(this.temp.Path, "missing")));

        foreach (string file in AppStore.Files)
        {
            string one = this.temp.Dir("one-" + file);
            File.WriteAllText(Path.Combine(one, file), "{}");
            Assert.False(FirstStartSetup.IsFirstStart(one));
        }

        File.WriteAllText(Path.Combine(folder, "other.json"), "{}");
        Assert.True(FirstStartSetup.IsFirstStart(folder));
    }

    [Fact]
    public void CheckGameFolder_FindsEdLaunch_AndTheLauncher()
    {
        string game = this.temp.Dir("Frontier/EDLaunch");
        File.WriteAllText(Path.Combine(game, "EDLaunch.exe"), "");
        File.WriteAllText(Path.Combine(game, "MinEdLauncher.exe"), "");
        string options = this.temp.Dir("Options");

        Assert.Equal(new GameFolderChecks(true, false, true, true), FirstStartSetup.CheckGameFolder(game, options));
    }

    [Fact]
    public void CheckGameFolder_FindsAProductFolder_InASteamLibrary()
    {
        string game = this.temp.Dir(@"steamapps\common\Elite Dangerous");
        Directory.CreateDirectory(Path.Combine(game, "Products", "elite-dangerous-odyssey-64"));

        GameFolderChecks checks = FirstStartSetup.CheckGameFolder(game, Path.Combine(this.temp.Path, "no-options"));

        Assert.Equal(new GameFolderChecks(true, true, false, false), checks);
    }

    [Fact]
    public void CheckGameFolder_EmptyOrMissingFolder_FindsNothing()
    {
        string empty = this.temp.Dir("empty");
        Assert.Equal(new GameFolderChecks(false, false, false, false), FirstStartSetup.CheckGameFolder(empty, ""));
        Assert.Equal(new GameFolderChecks(false, false, false, false), FirstStartSetup.CheckGameFolder("  ", ""));
        Assert.False(FirstStartSetup.CheckGameFolder(Path.Combine(this.temp.Path, "missing"), "").EliteFound);
    }

    [Fact]
    public void AccountChoices_SteamOnlyForASteamInstall()
    {
        Assert.Equal([SetupAccount.Frontier, SetupAccount.Steam], FirstStartSetup.AccountChoices(steamInstall: true));
        Assert.Equal([SetupAccount.Frontier], FirstStartSetup.AccountChoices(steamInstall: false));
    }

    [Fact]
    public void ExistingCmdr_ReusesTheSameAlias_InAnyCase()
    {
        Cmdr[] cmdrs = [new Cmdr { Index = 3, Username = "Jameson", Alias = "main" }];

        Assert.Same(cmdrs[0], FirstStartSetup.ExistingCmdr("Other", " MAIN ", cmdrs, out string? problem));
        Assert.Null(problem);
    }

    [Fact]
    public void ExistingCmdr_NewAlias_IsCheckedLikeAddCmdr()
    {
        Cmdr[] cmdrs = [new Cmdr { Index = 3, Username = "Jameson", Alias = "main" }];

        Assert.Null(FirstStartSetup.ExistingCmdr("Alt", "alt", cmdrs, out string? fine));
        Assert.Null(fine);
        Assert.Null(FirstStartSetup.ExistingCmdr("Alt", "has space", cmdrs, out string? bad));
        Assert.Equal("The alias can't contain spaces.", bad);
        Assert.Null(FirstStartSetup.ExistingCmdr("", "alt", cmdrs, out string? noName));
        Assert.Equal("Enter the CMDR name.", noName);
    }

    [Fact]
    public void BuildProfile_Frontier_UsesTheCmdr_OdysseyNoSets_CompanionAppsOn()
    {
        var cmdr = new Cmdr { Index = 4, Username = " Jameson ", Alias = "main" };

        Profile profile = FirstStartSetup.BuildProfile(SetupAccount.Frontier, cmdr, [], []);

        Assert.Equal("Jameson", profile.Name);
        Assert.Equal(4, profile.CmdrIndex);
        Assert.Equal("edo", profile.Product);
        Assert.False(profile.Vr);
        Assert.False(profile.SteamAccount);
        Assert.False(profile.SteamCompatible);
        Assert.Equal("", profile.BindingsSet);
        Assert.Equal("", profile.GraphicsSet);
        Assert.True(profile.CompanionApps);
        Assert.Empty(profile.CompanionAppIds);
    }

    [Fact]
    public void BuildProfile_Steam_HasNoCmdr_AndTicksTheCompanionApp()
    {
        Profile profile = FirstStartSetup.BuildProfile(SetupAccount.Steam, null, [7, 9, 7], []);

        Assert.Equal("Steam", profile.Name);
        Assert.Null(profile.CmdrIndex);
        Assert.True(profile.SteamAccount);
        Assert.True(profile.SteamCompatible);
        Assert.True(profile.CompanionApps);
        Assert.Equal([7, 9], profile.CompanionAppIds);
    }

    [Fact]
    public void BuildProfile_TakenName_GetsACopyName()
    {
        Profile profile = FirstStartSetup.BuildProfile(SetupAccount.Steam, null, [], ["steam", "Steam (copy)"]);

        Assert.Equal("Steam (copy 2)", profile.Name);
    }

    [Fact]
    public void BuildProfile_FrontierWithoutCmdr_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => FirstStartSetup.BuildProfile(SetupAccount.Frontier, null, [], []));
    }

    [Fact]
    public void Summary_NamesTheAccountAndTheApps()
    {
        var cmdr = new Cmdr { Index = 1, Username = "Jameson", Alias = "main" };
        Profile frontier = FirstStartSetup.BuildProfile(SetupAccount.Frontier, cmdr, [2], []);
        Profile steam = FirstStartSetup.BuildProfile(SetupAccount.Steam, null, [], []);

        Assert.Equal("Profile Jameson: CMDR Jameson [main], Odyssey, with ED-UP update, EDMC", FirstStartSetup.Summary(frontier, cmdr, ["ED-UP update", "EDMC"]));
        Assert.Equal("Profile Steam: Steam account, Odyssey", FirstStartSetup.Summary(steam, null, []));
    }
}
