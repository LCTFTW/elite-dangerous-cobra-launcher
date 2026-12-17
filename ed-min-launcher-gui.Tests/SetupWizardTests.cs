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
    public void BuildProfile_IsOdyssey_WithNoAccount_NoSets_CompanionAppsOn()
    {
        // v0.10: the first profile has no account of its own; the setup selects one next to it.
        Profile profile = FirstStartSetup.BuildProfile([7, 9, 7], []);

        Assert.Equal("Odyssey", profile.Name);
        Assert.Null(profile.CmdrIndex);
        Assert.Null(LaunchAccount.Preferred(profile));
        Assert.Equal("edo", profile.Product);
        Assert.False(profile.Vr);
        Assert.False(profile.SteamAccount);
        Assert.False(profile.SteamCompatible);
        Assert.Equal("", profile.BindingsSet);
        Assert.Equal("", profile.GraphicsSet);
        Assert.True(profile.CompanionApps);
        Assert.Equal([7, 9], profile.CompanionAppIds);
    }

    [Fact]
    public void BuildProfile_TakenName_GetsACopyName()
    {
        Profile profile = FirstStartSetup.BuildProfile([], ["odyssey", "Odyssey (copy)"]);

        Assert.Equal("Odyssey (copy 2)", profile.Name);
    }

    [Fact]
    public void Account_IsTheCmdr_OrTheSteamAccount()
    {
        var cmdr = new Cmdr { Index = 4, Username = "Jameson", Alias = "main" };

        Assert.Equal(LaunchAccount.Cmdr(4), FirstStartSetup.Account(SetupAccount.Frontier, cmdr));
        Assert.Equal(LaunchAccount.Steam, FirstStartSetup.Account(SetupAccount.Steam, cmdr));
        Assert.Equal(LaunchAccount.Steam, FirstStartSetup.Account(SetupAccount.Steam, null));
        Assert.Throws<ArgumentNullException>(() => FirstStartSetup.Account(SetupAccount.Frontier, null));
    }

    [Fact]
    public void Summary_NamesTheAccountTheProfileAndTheApps()
    {
        var cmdr = new Cmdr { Index = 1, Username = "Jameson", Alias = "main" };
        Profile profile = FirstStartSetup.BuildProfile([2], []);

        Assert.Equal("CMDR Jameson [main] with profile Odyssey (Odyssey), starting ED-UP update, EDMC",
            FirstStartSetup.Summary(LaunchAccount.Cmdr(1), cmdr, profile, ["ED-UP update", "EDMC"]));
        Assert.Equal("Steam account with profile Odyssey (Odyssey)", FirstStartSetup.Summary(LaunchAccount.Steam, null, profile, []));
    }
}
