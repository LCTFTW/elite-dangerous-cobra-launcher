using System.Text.Json.Nodes;

namespace ed_min_launcher_gui.Tests;

public sealed class AppStoreTests : IDisposable
{
    private readonly TempFolder dir = new();

    public void Dispose() => dir.Dispose();

    [Fact]
    public void MissingFiles_GiveDefaults_AndCreateNothing()
    {
        var store = new AppStore(dir.Path);

        Assert.Equal(new AppConfig(), store.Config);
        Assert.Empty(store.Cmdrs);
        Assert.Empty(store.Profiles);
        Assert.Empty(store.LoadMessages);
        Assert.Empty(dir.FileNames());
    }

    [Fact]
    public void V01Settings_EmptyArray_GivesDefaults()
    {
        dir.Write(AppStore.SettingsFile, "[]");

        var store = new AppStore(dir.Path);

        Assert.Equal(new AppConfig(), store.Config);
        Assert.Empty(store.LoadMessages);
    }

    [Fact]
    public void Settings_MixedCasingMissingAndExtraFields_Load()
    {
        dir.Write(AppStore.SettingsFile, """
            {
              "DryRun": true,
              "GAMEDIR": "C:\\Games\\ED",
              "lastProfileId": null,
              "somethingNew": 42
            }
            """);

        var store = new AppStore(dir.Path);

        Assert.True(store.Config.DryRun);
        Assert.Equal(@"C:\Games\ED", store.Config.GameDir);
        Assert.Null(store.Config.LastProfileId);
        Assert.Equal(5, store.Config.AutoRunDelay);
        Assert.Equal("", store.Config.MinEdLauncherExecutable);
        Assert.Empty(store.LoadMessages);
    }

    [Fact]
    public void V01Profiles_MixedCasingAndMissingFields_Load()
    {
        dir.Write(AppStore.CmdrsFile, """
            [ { "index": 0, "username": "Jameson", "alias": "main" },
              { "Index": 3, "Alias": "alt", "extra": "x" } ]
            """);
        dir.Write(AppStore.ProfilesFile, """
            [ { "id": 2, "name": "Alt", "CmdrIndex": 3, "product": null, "vr": false, "AutoRestart": true, "RestartDelay": null },
              { "id": 0, "name": "Main", "CmdrIndex": 0, "product": "edo" } ]
            """);

        var store = new AppStore(dir.Path);

        Assert.Equal([0, 3], store.Cmdrs.Select(c => c.Index));
        Assert.Equal("alt", store.GetCmdr(3)!.Alias);
        Assert.Equal("", store.GetCmdr(3)!.Username);

        // File order, not id order (v0.4: the user can move profiles).
        Assert.Equal([2, 0], store.Profiles.Select(p => p.Id));
        Profile alt = store.GetProfile(2)!;
        Assert.Equal(3, alt.CmdrIndex);
        Assert.Null(alt.Product);
        Assert.True(alt.AutoRestart);
        Assert.Equal(5, alt.RestartDelay);
        Profile main = store.GetProfile(0)!;
        Assert.Equal("edo", main.Product);
        Assert.False(main.Vr);
        Assert.False(main.AutoRestart);
        Assert.False(main.SteamCompatible);
        Assert.Empty(store.LoadMessages);
    }

    [Fact]
    public void MissingOrDuplicateIds_AreRepaired()
    {
        dir.Write(AppStore.ProfilesFile, """
            [ { "id": 1, "name": "A" }, { "id": 1, "name": "B" }, { "name": "C" } ]
            """);

        var store = new AppStore(dir.Path);

        Assert.Equal(["A", "B", "C"], store.Profiles.Select(p => p.Name));
        Assert.Equal([1, 2, 3], store.Profiles.Select(p => p.Id));
        Assert.Single(store.LoadMessages);
    }

    [Theory]
    [InlineData("\"oops\"", new int[0])]
    [InlineData("7", new int[0])]
    [InlineData("{ \"a\": [1] }", new int[0])]
    [InlineData("[1, \"x\", 2.5, null, 3]", new[] { 1, 3 })]
    public void WrongCompanionAppIds_DontCostTheProfiles(string json, int[] expected)
    {
        dir.Write(AppStore.ProfilesFile, $$"""[ { "id": 0, "name": "Main", "companionAppIds": {{json}}, "vr": true }, { "id": 1, "name": "Alt" } ]""");

        var store = new AppStore(dir.Path);

        Assert.Equal(["Main", "Alt"], store.Profiles.Select(p => p.Name));
        Assert.Equal(expected, store.GetProfile(0)!.CompanionAppIds);
        Assert.True(store.GetProfile(0)!.Vr);
        Assert.Empty(store.LoadMessages);
    }

    [Fact]
    public void UnreadableFile_IsBackedUp_AndDefaultsUsed()
    {
        dir.Write(AppStore.CmdrsFile, "{ not json");

        var store = new AppStore(dir.Path);

        Assert.Empty(store.Cmdrs);
        Assert.Single(store.LoadMessages);
        Assert.DoesNotContain(AppStore.CmdrsFile, dir.FileNames());
        Assert.Contains(dir.FileNames(), f => f.StartsWith(AppStore.CmdrsFile + ".", StringComparison.Ordinal) && f.EndsWith(".bak", StringComparison.Ordinal));
    }

    [Fact]
    public void ReadOnly_ChangesStayInMemory_AndNothingIsWritten()
    {
        dir.Write(AppStore.SettingsFile, """{ "gameDir": "C:\\Games\\ED" }""");
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "Main" } ]""");
        DateTime before = File.GetLastWriteTimeUtc(dir.File(AppStore.ProfilesFile));
        var store = new AppStore(dir.Path, readOnly: true);

        store.UpdateConfig(c => c with { WindowZoom = 1.5, LastProfileId = 0 });
        Assert.True(store.TryAddCmdr("someone", "alt"));
        Profile added = store.AddProfile(new Profile { Name = "Alt" });
        store.AddCompanion(new CompanionApp { Name = "Tool", Path = @"C:\Tools\tool.exe" });
        store.DeleteProfile(0);

        Assert.True(store.ReadOnly);
        Assert.Equal(1.5, store.Config.WindowZoom);
        Assert.Single(store.Cmdrs);
        Assert.Equal([added], store.Profiles);
        Assert.Single(store.Companions);
        Assert.Equal([AppStore.ProfilesFile, AppStore.SettingsFile], dir.FileNames());
        Assert.Equal("""{ "gameDir": "C:\\Games\\ED" }""", dir.Read(AppStore.SettingsFile));
        Assert.Equal(before, File.GetLastWriteTimeUtc(dir.File(AppStore.ProfilesFile)));
    }

    [Fact]
    public void ReadOnly_MissingFolder_IsNotCreated()
    {
        string data = Path.Combine(dir.Path, "data");
        var store = new AppStore(data, readOnly: true);

        store.UpdateConfig(c => c with { WindowZoom = 2.0 });

        Assert.False(Directory.Exists(data));
    }

    [Fact]
    public void ReadOnly_UnreadableFile_StaysAsItIs_AndIsReported()
    {
        dir.Write(AppStore.CmdrsFile, "{ not json");

        var store = new AppStore(dir.Path, readOnly: true);

        Assert.Empty(store.Cmdrs);
        Assert.Contains(AppStore.CmdrsFile, Assert.Single(store.LoadMessages));
        Assert.Equal([AppStore.CmdrsFile], dir.FileNames());
        Assert.Equal("{ not json", dir.Read(AppStore.CmdrsFile));
    }

    [Fact]
    public void Save_KeepsMixedCaseFieldNames()
    {
        var store = new AppStore(dir.Path);
        Assert.True(store.TryAddCmdr("Jameson", "main"));
        store.AddProfile(new Profile { Name = "Main", CmdrIndex = 0, Product = "edo", AutoRestart = true, RestartDelay = 7 });

        var profile = (JsonObject)JsonNode.Parse(dir.Read(AppStore.ProfilesFile))!.AsArray()[0]!;
        Assert.Equal(
            ["id", "name", "CmdrIndex", "product", "vr", "AutoRestart", "RestartDelay", "steamCompatible", "steamAccount", "extraArgs", "bindingsSet", "graphicsSet", "companionApps", "companionAppIds", "productDir"],
            profile.Select(p => p.Key));
        Assert.Equal(0, (int)profile["CmdrIndex"]!);
        Assert.True((bool)profile["AutoRestart"]!);
        Assert.Equal(7, (int)profile["RestartDelay"]!);

        var cmdr = (JsonObject)JsonNode.Parse(dir.Read(AppStore.CmdrsFile))!.AsArray()[0]!;
        Assert.Equal(["index", "username", "alias"], cmdr.Select(p => p.Key));
    }

    [Fact]
    public void SteamCompatible_LoadsAndSaves()
    {
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "A", "steamCompatible": true } ]""");
        var store = new AppStore(dir.Path);
        Assert.True(store.GetProfile(0)!.SteamCompatible);

        store.UpdateProfile(store.GetProfile(0)! with { SteamCompatible = false });

        var saved = (JsonObject)JsonNode.Parse(dir.Read(AppStore.ProfilesFile))!.AsArray()[0]!;
        Assert.False((bool)saved["steamCompatible"]!);
    }

    [Fact]
    public void SteamAccount_MissingIsFalse_SavesWithoutACmdr()
    {
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "A", "CmdrIndex": 0 } ]""");
        var store = new AppStore(dir.Path);
        Assert.False(store.GetProfile(0)!.SteamAccount);

        store.UpdateProfile(store.GetProfile(0)! with { CmdrIndex = null, SteamAccount = true, SteamCompatible = true });

        var saved = (JsonObject)JsonNode.Parse(dir.Read(AppStore.ProfilesFile))!.AsArray()[0]!;
        Assert.True((bool)saved["steamAccount"]!);
        Assert.Null(saved["CmdrIndex"]);
        Assert.True(new AppStore(dir.Path).GetProfile(0)!.SteamAccount);
    }

    [Fact]
    public void ExtraArgs_MissingLoadsEmpty_AndSaves()
    {
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "A" } ]""");
        var store = new AppStore(dir.Path);
        Assert.Equal("", store.GetProfile(0)!.ExtraArgs);

        store.UpdateProfile(store.GetProfile(0)! with { ExtraArgs = "/novr" });

        var saved = (JsonObject)JsonNode.Parse(dir.Read(AppStore.ProfilesFile))!.AsArray()[0]!;
        Assert.Equal("/novr", (string)saved["extraArgs"]!);
    }

    [Fact]
    public void BindingsSet_MissingLoadsEmpty_RenameUpdatesEveryUser()
    {
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "A" }, { "id": 1, "name": "B", "bindingsSet": "hotas" }, { "id": 2, "name": "C", "bindingsSet": "HOTAS" } ]""");
        var store = new AppStore(dir.Path);
        Assert.Equal("", store.GetProfile(0)!.BindingsSet);
        Assert.Equal(["B", "C"], store.ProfilesUsingSet(OptionsKind.Bindings, "Hotas"));

        store.RenameSet(OptionsKind.Bindings, "HOTAS", "Stick");

        var reloaded = new AppStore(dir.Path);
        Assert.Equal(["", "Stick", "Stick"], reloaded.Profiles.Select(p => p.BindingsSet));
    }

    [Fact]
    public void Profiles_KeepFileOrder_AndMoveUpAndDown()
    {
        dir.Write(AppStore.ProfilesFile, """[ { "id": 2, "name": "C" }, { "id": 0, "name": "A" }, { "id": 1, "name": "B" } ]""");
        var store = new AppStore(dir.Path);
        Assert.Equal(["C", "A", "B"], store.Profiles.Select(p => p.Name));

        Assert.True(store.MoveProfile(1, down: false));
        Assert.Equal(["C", "B", "A"], store.Profiles.Select(p => p.Name));
        Assert.True(store.MoveProfile(2, down: true));
        Assert.Equal(["B", "C", "A"], new AppStore(dir.Path).Profiles.Select(p => p.Name));

        // Already first or last, or unknown: nothing changes.
        Assert.False(store.MoveProfile(1, down: false));
        Assert.False(store.MoveProfile(0, down: true));
        Assert.False(store.MoveProfile(7, down: true));
        Assert.Equal(["B", "C", "A"], new AppStore(dir.Path).Profiles.Select(p => p.Name));

        // A new profile goes to the end, whatever its id.
        store.AddProfile(new Profile { Name = "D" });
        Assert.Equal(["B", "C", "A", "D"], new AppStore(dir.Path).Profiles.Select(p => p.Name));
    }

    [Fact]
    public void GraphicsSet_IsSeparateFromBindingsSet()
    {
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "A", "bindingsSet": "VR" }, { "id": 1, "name": "B", "graphicsSet": "VR" } ]""");
        var store = new AppStore(dir.Path);
        Assert.Equal("", store.GetProfile(0)!.GraphicsSet);
        Assert.Equal(["A"], store.ProfilesUsingSet(OptionsKind.Bindings, "VR"));
        Assert.Equal(["B"], store.ProfilesUsingSet(OptionsKind.Graphics, "VR"));

        store.RenameSet(OptionsKind.Graphics, "VR", "Flat");

        var reloaded = new AppStore(dir.Path);
        Assert.Equal(["VR", ""], reloaded.Profiles.Select(p => p.BindingsSet));
        Assert.Equal(["", "Flat"], reloaded.Profiles.Select(p => p.GraphicsSet));
    }

    [Fact]
    public void ColorMode_DefaultsToSystem_LoadsAndSaves()
    {
        dir.Write(AppStore.SettingsFile, """{ "dryRun": false }""");
        var store = new AppStore(dir.Path);
        Assert.Equal("system", store.Config.ColorMode);

        store.UpdateConfig(c => c with { ColorMode = "dark" });

        var saved = (JsonObject)JsonNode.Parse(dir.Read(AppStore.SettingsFile))!;
        Assert.Equal("dark", (string)saved["colorMode"]!);
        Assert.Equal("dark", new AppStore(dir.Path).Config.ColorMode);
    }

    [Fact]
    public void HideTokens_DefaultsToTrue_WhenMissing()
    {
        dir.Write(AppStore.SettingsFile, """{ "dryRun": true }""");
        Assert.True(new AppStore(dir.Path).Config.HideTokens);

        dir.Write(AppStore.SettingsFile, """{ "hideTokens": false }""");
        Assert.False(new AppStore(dir.Path).Config.HideTokens);
    }

    [Fact]
    public void UpdateFields_DefaultWhenMissing_AndRoundTrip()
    {
        // v0.8.2 and older files have neither field: checks are on, never checked.
        dir.Write(AppStore.SettingsFile, """{ "dryRun": true }""");
        var store = new AppStore(dir.Path);
        Assert.True(store.Config.CheckForUpdates);
        Assert.Null(store.Config.LastUpdateCheck);

        var when = new DateTimeOffset(2026, 12, 15, 9, 30, 0, TimeSpan.FromHours(1));
        store.UpdateConfig(c => c with { CheckForUpdates = false, LastUpdateCheck = when });

        var reloaded = new AppStore(dir.Path);
        Assert.False(reloaded.Config.CheckForUpdates);
        Assert.Equal(when, reloaded.Config.LastUpdateCheck);
        Assert.True(reloaded.Config.DryRun);
    }

    [Fact]
    public void PrimaryControls_NullWhenMissingOrNotAList_AndRoundTrip()
    {
        dir.Write(AppStore.SettingsFile, """{ "dryRun": true }""");
        Assert.Null(new AppStore(dir.Path).Config.PrimaryControls);
        dir.Write(AppStore.SettingsFile, """{ "primaryControls": null }""");
        Assert.Null(new AppStore(dir.Path).Config.PrimaryControls);
        dir.Write(AppStore.SettingsFile, """{ "primaryControls": { "a": 1 }, "dryRun": true }""");
        Assert.Null(new AppStore(dir.Path).Config.PrimaryControls);
        Assert.True(new AppStore(dir.Path).Config.DryRun);
        dir.Write(AppStore.SettingsFile, """{ "primaryControls": [" YawAxisRaw ", 5, "", "UseBoostJuice", "YawAxisRaw"] }""");
        var store = new AppStore(dir.Path);
        Assert.Equal(["YawAxisRaw", "UseBoostJuice"], store.Config.PrimaryControls!);

        // An empty list is a choice (nothing shown), not the defaults.
        store.UpdateConfig(c => c with { PrimaryControls = NameList.Create([]) });

        var reloaded = new AppStore(dir.Path);
        Assert.Equal([], reloaded.Config.PrimaryControls!);
        Assert.Equal(store.Config, reloaded.Config);
    }

    [Fact]
    public void DeviceNames_EmptyWhenMissingOrNotAnObject_AndRoundTrip()
    {
        dir.Write(AppStore.SettingsFile, """{ "dryRun": true }""");
        Assert.Empty(new AppStore(dir.Path).Config.DeviceNames);
        dir.Write(AppStore.SettingsFile, """{ "deviceNames": null }""");
        Assert.Empty(new AppStore(dir.Path).Config.DeviceNames);
        dir.Write(AppStore.SettingsFile, """{ "deviceNames": [1, 2], "dryRun": true }""");
        Assert.Empty(new AppStore(dir.Path).Config.DeviceNames);
        Assert.True(new AppStore(dir.Path).Config.DryRun);
        dir.Write(AppStore.SettingsFile, """{ "deviceNames": { "231D0200": " Right stick ", "231D0201": 5, "": "x", "SaitekX52": "" } }""");
        var store = new AppStore(dir.Path);
        Assert.Equal([new("231D0200", "Right stick")], store.Config.DeviceNames);

        store.UpdateConfig(c => c with { DeviceNames = c.DeviceNames.With("231d0201", "Left stick").With("231D0200", " ") });

        var reloaded = new AppStore(dir.Path);
        Assert.Equal([new("231d0201", "Left stick")], reloaded.Config.DeviceNames);
        Assert.Equal("Left stick", reloaded.Config.DeviceNames["231D0201"]);
        Assert.Equal(store.Config, reloaded.Config);
        Assert.Contains("\"deviceNames\": {", dir.Read(AppStore.SettingsFile));
    }

    [Fact]
    public void LogToFile_DefaultsToFalse_AndRoundTrips()
    {
        dir.Write(AppStore.SettingsFile, """{ "dryRun": true }""");
        var store = new AppStore(dir.Path);
        Assert.False(store.Config.LogToFile);

        store.UpdateConfig(c => c with { LogToFile = true });
        Assert.True(new AppStore(dir.Path).Config.LogToFile);
        Assert.Contains("\"logToFile\": true", dir.Read(AppStore.SettingsFile));
    }

    [Fact]
    public void WindowFields_MissingGiveDefaults_AndRoundTrip()
    {
        dir.Write(AppStore.SettingsFile, """{ "dryRun": true, "autoRunDelay": 7 }""");
        var store = new AppStore(dir.Path);
        Assert.Equal(1.0, store.Config.WindowZoom);
        Assert.Null(store.Config.WindowLeft);
        Assert.Null(store.Config.WindowTop);

        store.UpdateConfig(c => c with { WindowZoom = 1.25, WindowLeft = -1200, WindowTop = 40 });
        var reloaded = new AppStore(dir.Path).Config;
        Assert.Equal(1.25, reloaded.WindowZoom);
        Assert.Equal(-1200, reloaded.WindowLeft);
        Assert.Equal(40, reloaded.WindowTop);
        Assert.True(reloaded.DryRun);
        Assert.Equal(7, reloaded.AutoRunDelay);
        Assert.Contains("\"windowZoom\": 1.25", dir.Read(AppStore.SettingsFile));
    }

    [Fact]
    public void WindowZoom_OutOfRange_LoadsUnchanged()
    {
        // Clamping happens where the zoom is used; loading must not fail or rewrite the file.
        string json = """{ "windowZoom": 99, "windowLeft": 99999 }""";
        dir.Write(AppStore.SettingsFile, json);

        var store = new AppStore(dir.Path);

        Assert.Equal(99, store.Config.WindowZoom);
        Assert.Equal(99999, store.Config.WindowLeft);
        Assert.Empty(store.LoadMessages);
        Assert.Equal(json, dir.Read(AppStore.SettingsFile));
    }

    [Fact]
    public void Save_RoundTrips()
    {
        var store = new AppStore(dir.Path);
        store.UpdateConfig(c => c with { DryRun = true, GameDir = @"D:\ED", LastProfileId = 4, AutoRunDelay = 9 });
        store.TryAddCmdr("Jameson", "main");
        store.AddProfile(new Profile { Name = "Main", CmdrIndex = 0, Vr = true });

        var reloaded = new AppStore(dir.Path);

        Assert.Equal(store.Config, reloaded.Config);
        Assert.Equal(store.Cmdrs, reloaded.Cmdrs);
        Assert.Equal(store.Profiles, reloaded.Profiles);
    }

    [Fact]
    public void LastCmdrFields_MissingGiveDefaults_AndRoundTrip()
    {
        dir.Write(AppStore.SettingsFile, """{ "dryRun": true, "lastProfileId": 3 }""");
        var store = new AppStore(dir.Path);
        Assert.Null(store.Config.LastCmdrIndex);
        Assert.False(store.Config.LastSteamAccount);

        store.RememberLaunch(5, LaunchAccount.Cmdr(2));
        var reloaded = new AppStore(dir.Path).Config;
        Assert.Equal(5, reloaded.LastProfileId);
        Assert.Equal(2, reloaded.LastCmdrIndex);
        Assert.False(reloaded.LastSteamAccount);
        Assert.True(reloaded.DryRun);
        Assert.Contains("\"lastCmdrIndex\": 2", dir.Read(AppStore.SettingsFile));

        store.RememberLaunch(6, LaunchAccount.Steam);
        reloaded = new AppStore(dir.Path).Config;
        Assert.Equal(6, reloaded.LastProfileId);
        Assert.Null(reloaded.LastCmdrIndex);
        Assert.True(reloaded.LastSteamAccount);
    }

    [Fact]
    public void RememberedAccount_NewFile_UsesTheSavedAccount()
    {
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");
        store.TryAddCmdr("b", "b");
        Profile profile = store.AddProfile(new Profile { Name = "p", CmdrIndex = 0 });

        store.RememberLaunch(profile.Id, LaunchAccount.Cmdr(1));
        Assert.Equal(LaunchAccount.Cmdr(1), new AppStore(dir.Path).RememberedAccount());

        store.RememberLaunch(profile.Id, LaunchAccount.Steam);
        Assert.Equal(LaunchAccount.Steam, new AppStore(dir.Path).RememberedAccount());
    }

    [Fact]
    public void RememberedAccount_OldFile_ComesFromTheLastProfile()
    {
        // v0.9 and older: no lastCmdrIndex; the last launch was that profile with its own CMDR or the Steam account.
        dir.Write(AppStore.CmdrsFile, """[ { "index": 0, "username": "a", "alias": "a" }, { "index": 4, "username": "b", "alias": "b" } ]""");
        dir.Write(AppStore.ProfilesFile, """
            [ { "id": 0, "name": "main", "CmdrIndex": 4 },
              { "id": 1, "name": "steam", "steamAccount": true, "steamCompatible": true },
              { "id": 2, "name": "none" } ]
            """);

        dir.Write(AppStore.SettingsFile, """{ "lastProfileId": 0 }""");
        Assert.Equal(LaunchAccount.Cmdr(4), new AppStore(dir.Path).RememberedAccount());

        dir.Write(AppStore.SettingsFile, """{ "lastProfileId": 1 }""");
        Assert.Equal(LaunchAccount.Steam, new AppStore(dir.Path).RememberedAccount());

        dir.Write(AppStore.SettingsFile, """{ "lastProfileId": 2 }""");
        Assert.Null(new AppStore(dir.Path).RememberedAccount());

        // The old Steam-login tick: v0.9 launched it with Steam when Steam started the launcher, else with its CMDR.
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "main", "CmdrIndex": 4, "steamCompatible": true } ]""");
        dir.Write(AppStore.SettingsFile, """{ "lastProfileId": 0 }""");
        Assert.Equal(LaunchAccount.Steam, new AppStore(dir.Path).RememberedAccount(startedBySteam: true));
        Assert.Equal(LaunchAccount.Cmdr(4), new AppStore(dir.Path).RememberedAccount(startedBySteam: false));
        dir.Write(AppStore.SettingsFile, """{ "lastProfileId": 0, "lastCmdrIndex": 4 }""");
        Assert.Equal(LaunchAccount.Cmdr(4), new AppStore(dir.Path).RememberedAccount(startedBySteam: true));

        dir.Write(AppStore.SettingsFile, """{ "lastProfileId": 9 }""");
        Assert.Null(new AppStore(dir.Path).RememberedAccount());

        dir.Write(AppStore.SettingsFile, """{ "dryRun": true }""");
        Assert.Null(new AppStore(dir.Path).RememberedAccount());
    }

    [Fact]
    public void RememberedAccount_SavedCmdrWins_OverTheProfilesOwn()
    {
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "main", "CmdrIndex": 4 } ]""");
        dir.Write(AppStore.SettingsFile, """{ "lastProfileId": 0, "lastCmdrIndex": 1 }""");

        Assert.Equal(LaunchAccount.Cmdr(1), new AppStore(dir.Path).RememberedAccount());
    }

    [Fact]
    public void DeleteCmdr_TheLastLaunched_StaysRemembered_AndANewCmdrNeverGetsItsIndex()
    {
        // Kept, so auto-run finds it missing instead of falling back to another account.
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");
        store.TryAddCmdr("b", "b");
        Profile profile = store.AddProfile(new Profile { Name = "p" });
        store.RememberLaunch(profile.Id, LaunchAccount.Cmdr(1));

        Assert.True(store.DeleteCmdr(1));
        Assert.Equal(LaunchAccount.Cmdr(1), store.RememberedAccount());

        store.TryAddCmdr("c", "c");
        Assert.Equal([0, 2], store.Cmdrs.Select(c => c.Index));
    }

    [Fact]
    public void CmdrIndex_IsMaxPlusOne_AfterDelete()
    {
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");
        store.TryAddCmdr("b", "b");
        store.TryAddCmdr("c", "c");
        Assert.True(store.DeleteCmdr(1));

        store.TryAddCmdr("d", "d");

        Assert.Equal([0, 2, 3], store.Cmdrs.Select(c => c.Index));
    }

    [Fact]
    public void ProfileId_IsMaxPlusOne_AfterDelete()
    {
        var store = new AppStore(dir.Path);
        store.AddProfile(new Profile { Name = "a" });
        store.AddProfile(new Profile { Name = "b" });
        store.AddProfile(new Profile { Name = "c" });
        store.DeleteProfile(0);

        Profile added = store.AddProfile(new Profile { Id = 99, Name = "d" });

        Assert.Equal(3, added.Id);
        Assert.Equal([1, 2, 3], store.Profiles.Select(p => p.Id));
    }

    [Fact]
    public void DeleteProfile_TheLastLaunched_ForgetsIt_SoANewProfileIsNoAutoLaunchTarget()
    {
        var store = new AppStore(dir.Path);
        store.AddProfile(new Profile { Name = "a" });
        Profile last = store.AddProfile(new Profile { Name = "b" });
        store.UpdateConfig(c => c with { LastProfileId = last.Id });

        store.DeleteProfile(last.Id);
        Profile added = store.AddProfile(new Profile { Name = "new" });

        Assert.Null(store.Config.LastProfileId);
        Assert.Null(new AppStore(dir.Path).Config.LastProfileId);
        Assert.Equal(last.Id, added.Id); // max + 1 as before; harmless now that nothing points at it
    }

    [Fact]
    public void AddProfile_AfterId_GoesRightAfterIt_WithANewId_AlsoOnDisk()
    {
        var store = new AppStore(dir.Path);
        Profile a = store.AddProfile(new Profile { Name = "a" });
        store.AddProfile(new Profile { Name = "b" });
        store.AddProfile(new Profile { Name = "c" });

        Profile copy = store.AddProfile(a with { Name = "a (copy)", Vr = true }, afterId: a.Id);

        Assert.Equal(3, copy.Id);
        Assert.True(copy.Vr);
        Assert.Equal(["a", "a (copy)", "b", "c"], store.Profiles.Select(p => p.Name));
        Assert.Equal(["a", "a (copy)", "b", "c"], new AppStore(dir.Path).Profiles.Select(p => p.Name));
        Assert.Equal(a, store.GetProfile(a.Id));
    }

    [Fact]
    public void AddProfile_AfterTheLast_OrAMissingId_GoesAtTheEnd()
    {
        var store = new AppStore(dir.Path);
        store.AddProfile(new Profile { Name = "a" });
        Profile b = store.AddProfile(new Profile { Name = "b" });

        store.AddProfile(new Profile { Name = "after b" }, afterId: b.Id);
        store.AddProfile(new Profile { Name = "after 42" }, afterId: 42);

        Assert.Equal(["a", "b", "after b", "after 42"], store.Profiles.Select(p => p.Name));
    }

    [Fact]
    public void AddProfile_AfterId_StillSkipsTheLastLaunchedId()
    {
        var store = new AppStore(dir.Path);
        Profile a = store.AddProfile(new Profile { Name = "a" });
        store.UpdateConfig(c => c with { LastProfileId = 7 });

        Profile copy = store.AddProfile(a with { Name = "copy" }, afterId: a.Id);

        Assert.Equal(8, copy.Id);
    }

    [Theory]
    [InlineData("Main", new string[0], "Main (copy)")]
    [InlineData("Main", new[] { "Main", "main (COPY)" }, "Main (copy 2)")]
    [InlineData(" Main ", new[] { "Main (copy)", "Main (copy 2)", "Main (copy 4)" }, "Main (copy 3)")]
    public void CopyName_FirstFreeName(string name, string[] taken, string expected) =>
        Assert.Equal(expected, AppStore.CopyName(name, taken));

    [Fact]
    public void DeleteProfile_AnotherOne_KeepsTheLastLaunched()
    {
        var store = new AppStore(dir.Path);
        Profile first = store.AddProfile(new Profile { Name = "a" });
        Profile second = store.AddProfile(new Profile { Name = "b" });
        store.UpdateConfig(c => c with { LastProfileId = first.Id });

        store.DeleteProfile(second.Id);

        Assert.Equal(first.Id, store.Config.LastProfileId);
    }

    [Fact]
    public void AddProfile_NeverReusesAStaleLastLaunchedId()
    {
        // A settings file from before v0.7 can still name a deleted profile.
        dir.Write(AppStore.SettingsFile, """{ "lastProfileId": 1 }""");
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "a" } ]""");
        var store = new AppStore(dir.Path);

        Profile added = store.AddProfile(new Profile { Name = "new" });

        Assert.Equal(2, added.Id);
    }

    [Fact]
    public void Save_UsesATempNamePerProcess_AndLeavesNoneBehind()
    {
        // Another window's half-written temp file on the same folder must not be touched.
        string otherWindowsTmp = AppStore.SettingsFile + ".tmp";
        dir.Write(otherWindowsTmp, "another window's save in progress");
        var store = new AppStore(dir.Path);

        store.UpdateConfig(c => c with { DryRun = true });

        Assert.Equal([AppStore.SettingsFile, otherWindowsTmp], dir.FileNames());
        Assert.Equal("another window's save in progress", dir.Read(otherWindowsTmp));
    }

    [Fact]
    public void DuplicateAlias_IsRefused_CaseInsensitive()
    {
        var store = new AppStore(dir.Path);
        Assert.True(store.TryAddCmdr("a", "Main"));

        Assert.False(store.TryAddCmdr("b", "main"));
        Assert.Single(store.Cmdrs);
    }

    [Fact]
    public void RenameCmdr_ChangesOnlyTheName_AlsoOnDisk()
    {
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");
        store.TryAddCmdr("b", "b");
        store.AddProfile(new Profile { Name = "One", CmdrIndex = 0 });

        Assert.True(store.RenameCmdr(0, "Jameson"));
        Assert.False(store.RenameCmdr(7, "Nobody"));

        foreach (AppStore s in new[] { store, new AppStore(dir.Path) })
        {
            Assert.Equal([(0, "Jameson", "a"), (1, "b", "b")], s.Cmdrs.Select(c => (c.Index, c.Username, c.Alias)));
            Assert.Equal(["One"], s.ProfilesUsingCmdr(0));
        }
    }

    [Fact]
    public void MoveCmdr_ChangesTheOrder_AlsoOnDisk_AndKeepsTheProfiles()
    {
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");
        store.TryAddCmdr("b", "b");
        store.TryAddCmdr("c", "c");
        store.AddProfile(new Profile { Name = "One", CmdrIndex = 2 });

        Assert.True(store.MoveCmdr(2, down: false));
        Assert.True(store.MoveCmdr(0, down: true));

        // Already first or last, or unknown: nothing changes.
        Assert.False(store.MoveCmdr(2, down: false));
        Assert.False(store.MoveCmdr(1, down: true));
        Assert.False(store.MoveCmdr(7, down: true));

        foreach (AppStore s in new[] { store, new AppStore(dir.Path) })
        {
            Assert.Equal([(2, "c"), (0, "a"), (1, "b")], s.Cmdrs.Select(c => (c.Index, c.Alias)));
            Assert.Equal("c", s.GetCmdr(s.Profiles[0].CmdrIndex)!.Alias);
        }
    }

    [Fact]
    public void DeleteCmdr_UsedByProfiles_ClearsTheirCmdr_AlsoOnDisk()
    {
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");
        store.TryAddCmdr("b", "b");
        store.AddProfile(new Profile { Name = "One", CmdrIndex = 0, Vr = true });
        store.AddProfile(new Profile { Name = "Two", CmdrIndex = 0 });
        store.AddProfile(new Profile { Name = "Other", CmdrIndex = 1 });
        Assert.Equal(["One", "Two"], store.ProfilesUsingCmdr(0));

        Assert.True(store.DeleteCmdr(0));

        foreach (AppStore s in new[] { store, new AppStore(dir.Path) })
        {
            Assert.Equal([1], s.Cmdrs.Select(c => c.Index));
            Assert.Equal([null, null, 1], s.Profiles.Select(p => p.CmdrIndex));
            Assert.True(s.Profiles[0].Vr);
            Assert.Empty(s.ProfilesUsingCmdr(0));
        }
    }

    [Fact]
    public void DeleteCmdr_Unused_KeepsTheProfiles()
    {
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");
        store.TryAddCmdr("b", "b");
        store.AddProfile(new Profile { Name = "One", CmdrIndex = 1 });

        Assert.True(store.DeleteCmdr(0));

        Assert.Equal([1], store.Cmdrs.Select(c => c.Index));
        Assert.Equal([1], store.Profiles.Select(p => p.CmdrIndex));
    }

    [Fact]
    public void DeleteCmdr_Missing_ReturnsFalse()
    {
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");

        Assert.False(store.DeleteCmdr(7));
        Assert.Single(store.Cmdrs);
    }

    [Fact]
    public void DeleteCmdr_TheHighest_ACmdrAddedAfterwards_DoesntAttachToTheClearedProfiles()
    {
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");
        store.TryAddCmdr("b", "b");
        store.AddProfile(new Profile { Name = "One", CmdrIndex = 1 });
        store.DeleteCmdr(1);

        store.TryAddCmdr("c", "c");

        Assert.Equal(1, store.Cmdrs[^1].Index);
        Assert.Null(store.Profiles[0].CmdrIndex);
    }

    [Fact]
    public void AddCmdr_SkipsAnIndexAProfileStillPointsAt()
    {
        var store = new AppStore(dir.Path);
        store.TryAddCmdr("a", "a");
        store.AddProfile(new Profile { Name = "Dangling", CmdrIndex = 3 });

        store.TryAddCmdr("b", "b");

        Assert.Equal([0, 4], store.Cmdrs.Select(c => c.Index));
    }

    [Fact]
    public void Saves_LeaveOnlyGuiFiles_AndNoTmp()
    {
        var store = new AppStore(dir.Path);
        store.UpdateConfig(c => c with { DryRun = true });
        store.UpdateConfig(c => c with { AutoRun = true });
        store.TryAddCmdr("a", "a");
        store.TryAddCmdr("b", "b");
        store.DeleteCmdr(1);
        Profile p = store.AddProfile(new Profile { Name = "x" });
        store.UpdateProfile(p with { Name = "y" });
        store.DeleteProfile(p.Id);

        Assert.Equal([AppStore.CmdrsFile, AppStore.ProfilesFile, AppStore.SettingsFile], dir.FileNames());
    }

    [Fact]
    public void Save_CreatesMissingFolder()
    {
        string folder = Path.Combine(dir.Path, "sub", "folder");
        var store = new AppStore(folder);

        store.UpdateConfig(c => c with { DryRun = true });

        Assert.True(File.Exists(Path.Combine(folder, AppStore.SettingsFile)));
    }

    [Fact]
    public void UpdateConfig_WithoutChange_DoesNotWrite()
    {
        var store = new AppStore(dir.Path);

        store.UpdateConfig(c => c with { });

        Assert.Empty(dir.FileNames());
    }

    [Fact]
    public void Companions_MissingFileAndFields_GiveDefaults()
    {
        dir.Write(AppStore.ProfilesFile, """[ { "id": 0, "name": "A" } ]""");
        var store = new AppStore(dir.Path);

        Assert.Empty(store.Companions);
        Assert.False(store.Config.CompanionAppsEnabled);
        Assert.False(store.GetProfile(0)!.CompanionApps);
        Assert.Empty(store.GetProfile(0)!.CompanionAppIds);

        dir.Write(AppStore.CompanionsFile, """[ { "id": 4, "path": "C:\\Apps\\edmc.exe", "args": null } ]""");
        CompanionApp app = Assert.Single(new AppStore(dir.Path).Companions);
        Assert.Equal(4, app.Id);
        Assert.Equal("", app.Name);
        Assert.Equal("", app.Args);
        Assert.Equal(CompanionApp.ParallelMode, app.Mode);
        Assert.False(app.IsPreLaunch);
        Assert.True(app.KillOnQuit);
        Assert.False(app.DefaultOn);
    }

    [Theory]
    [InlineData("preLaunch", true)]
    [InlineData("PRELAUNCH", true)]
    [InlineData("parallel", false)]
    [InlineData("afterGame", false)]
    [InlineData("", false)]
    public void Companion_Mode_IsCaseInsensitive_UnknownMeansParallel(string mode, bool preLaunch)
    {
        dir.Write(AppStore.CompanionsFile, $$"""[ { "id": 0, "mode": "{{mode}}" } ]""");

        Assert.Equal(preLaunch, new AppStore(dir.Path).Companions[0].IsPreLaunch);
    }

    [Fact]
    public void Companions_RoundTrip_WithFieldNames()
    {
        var store = new AppStore(dir.Path);
        store.AddCompanion(new CompanionApp
        {
            Name = "ED-UP update",
            Path = @"C:\EDUP\ed-up-launcher.exe",
            Args = "--dir \"{productDir}\"",
            Mode = CompanionApp.PreLaunchMode,
            DefaultOn = true,
        });
        store.AddCompanion(new CompanionApp { Name = "EDMC", Path = @"C:\EDMC\EDMarketConnector.exe", KillOnQuit = true });
        store.AddProfile(new Profile { Name = "Main", CompanionApps = true, CompanionAppIds = [1, 0] });

        var reloaded = new AppStore(dir.Path);

        Assert.Equal(store.Companions, reloaded.Companions);
        Assert.Equal(store.Profiles, reloaded.Profiles);
        Assert.Equal([1, 0], reloaded.Profiles[0].CompanionAppIds);
        var app = (JsonObject)JsonNode.Parse(dir.Read(AppStore.CompanionsFile))!.AsArray()[0]!;
        Assert.Equal(["id", "name", "path", "args", "mode", "killOnQuit", "defaultOn"], app.Select(p => p.Key));
        Assert.Equal("preLaunch", (string)app["mode"]!);
    }

    [Fact]
    public void Profile_CompanionAppIds_CompareByValue()
    {
        Assert.Equal(new Profile { CompanionAppIds = [1, 2] }, new Profile { CompanionAppIds = [1, 2] });
        Assert.NotEqual(new Profile { CompanionAppIds = [1, 2] }, new Profile { CompanionAppIds = [2, 1] });
    }

    [Fact]
    public void AddCompanion_ToEmptyList_SwitchesOn_AndSaves()
    {
        var store = new AppStore(dir.Path);

        CompanionApp added = store.AddCompanion(new CompanionApp { Id = 9, Name = "a" });

        Assert.Equal(0, added.Id);
        Assert.True(store.Config.CompanionAppsEnabled);
        Assert.True(new AppStore(dir.Path).Config.CompanionAppsEnabled);
    }

    [Fact]
    public void AddCompanion_ToNonEmptyList_LeavesSwitchAlone()
    {
        var store = new AppStore(dir.Path);
        store.AddCompanion(new CompanionApp { Name = "a" });
        store.UpdateConfig(c => c with { CompanionAppsEnabled = false });

        store.AddCompanion(new CompanionApp { Name = "b" });

        Assert.False(store.Config.CompanionAppsEnabled);
    }

    [Fact]
    public void AddCompanion_AfterRemovingAll_SwitchesOnAgain()
    {
        var store = new AppStore(dir.Path);
        store.AddCompanion(new CompanionApp { Name = "a" });
        store.UpdateConfig(c => c with { CompanionAppsEnabled = false });
        store.RemoveCompanion(0);

        store.AddCompanion(new CompanionApp { Name = "b" });

        Assert.True(store.Config.CompanionAppsEnabled);
    }

    [Fact]
    public void RemoveCompanion_UnticksItInEveryProfile()
    {
        var store = new AppStore(dir.Path);
        store.AddCompanion(new CompanionApp { Name = "a" });
        store.AddCompanion(new CompanionApp { Name = "b" });
        store.AddProfile(new Profile { Name = "One", CompanionAppIds = [0, 1] });
        store.AddProfile(new Profile { Name = "Two", CompanionAppIds = [1] });
        store.AddProfile(new Profile { Name = "Three", CompanionAppIds = [0] });
        Assert.Equal(["One", "Two"], store.ProfilesUsingCompanion(1));

        store.RemoveCompanion(1);

        var reloaded = new AppStore(dir.Path);
        Assert.Equal([0], reloaded.Companions.Select(a => a.Id));
        Assert.Equal([[0], [], [0]], reloaded.Profiles.Select(p => p.CompanionAppIds.ToArray()));
        Assert.Empty(reloaded.ProfilesUsingCompanion(1));

        // A new app takes max+1 = 1 again and must not be ticked anywhere.
        Assert.Equal(1, store.AddCompanion(new CompanionApp { Name = "c" }).Id);
        Assert.Empty(store.ProfilesUsingCompanion(1));
    }

    [Fact]
    public void AddCompanionToProfiles_TicksIt_AndSwitchesCompanionAppsOn()
    {
        var store = new AppStore(dir.Path);
        store.AddCompanion(new CompanionApp { Name = "a" });
        store.AddCompanion(new CompanionApp { Name = "b" });
        store.AddProfile(new Profile { Name = "One", CompanionAppIds = [0] });
        store.AddProfile(new Profile { Name = "Two", CompanionApps = true, CompanionAppIds = [1] });
        store.AddProfile(new Profile { Name = "Three" });

        store.AddCompanionToProfiles(1, [0, 1, 99]);

        var reloaded = new AppStore(dir.Path);
        Assert.Equal([[0, 1], [1], []], reloaded.Profiles.Select(p => p.CompanionAppIds.ToArray()));
        Assert.Equal([true, true, false], reloaded.Profiles.Select(p => p.CompanionApps));
    }

    [Fact]
    public void AddCompanionToProfiles_NothingToChange_DoesNotSave()
    {
        var store = new AppStore(dir.Path);
        store.AddCompanion(new CompanionApp { Name = "a" });

        store.AddCompanionToProfiles(0, [5]);

        Assert.DoesNotContain(AppStore.ProfilesFile, dir.FileNames());
    }

    [Fact]
    public void RemoveCompanion_UnusedOrMissing_DoesNotTouchProfiles()
    {
        var store = new AppStore(dir.Path);
        store.AddCompanion(new CompanionApp { Name = "a" });

        store.RemoveCompanion(5);
        store.RemoveCompanion(0);

        Assert.Empty(store.Companions);
        Assert.DoesNotContain(AppStore.ProfilesFile, dir.FileNames());
    }

    [Fact]
    public void UpdateCompanion_ReplacesById_AndMissingThrows()
    {
        var store = new AppStore(dir.Path);
        CompanionApp a = store.AddCompanion(new CompanionApp { Name = "a" });

        store.UpdateCompanion(a with { Name = "A", DefaultOn = true });

        Assert.Equal("A", new AppStore(dir.Path).Companions[0].Name);
        Assert.Throws<InvalidOperationException>(() => store.UpdateCompanion(a with { Id = 3 }));
    }

    [Fact]
    public void MoveCompanion_SwapsWithNeighbour_AndRefusesAtTheEnds()
    {
        var store = new AppStore(dir.Path);
        store.AddCompanion(new CompanionApp { Name = "a" });
        store.AddCompanion(new CompanionApp { Name = "b" });
        store.AddCompanion(new CompanionApp { Name = "c" });

        Assert.True(store.MoveCompanion(2, down: false));
        Assert.False(store.MoveCompanion(0, down: false));
        Assert.False(store.MoveCompanion(1, down: true));
        Assert.False(store.MoveCompanion(7, down: true));

        Assert.Equal(["a", "c", "b"], new AppStore(dir.Path).Companions.Select(a => a.Name));
    }

    [Fact]
    public void Companions_BadFile_IsBackedUp()
    {
        dir.Write(AppStore.CompanionsFile, "{ not json");

        var store = new AppStore(dir.Path);

        Assert.Empty(store.Companions);
        Assert.Contains(store.LoadMessages, m => m.StartsWith(AppStore.CompanionsFile, StringComparison.Ordinal));
        Assert.DoesNotContain(AppStore.CompanionsFile, dir.FileNames());
    }
}
