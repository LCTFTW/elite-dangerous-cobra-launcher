using System.Collections;

namespace ed_min_launcher_gui.Tests;

public sealed class SteamLaunchTests
{
    private static Hashtable Env(params (string Name, string Value)[] vars)
    {
        var env = new Hashtable { ["PATH"] = @"C:\Windows" };
        foreach ((string name, string value) in vars)
        {
            env[name] = value;
        }

        return env;
    }

    [Theory]
    [InlineData("SteamAppId", "359320")]
    [InlineData("SteamGameId", "359320")]
    [InlineData("STEAMAPPID", "359320")]
    [InlineData("SteamAppId", " 359320 ")]
    public void EliteAppId_IsStartedBySteam(string name, string value)
    {
        Assert.True(SteamLaunch.IsStartedBySteam(Env((name, value))));
    }

    [Theory]
    [InlineData("SteamAppId", "0")]
    [InlineData("SteamAppId", "")]
    [InlineData("SteamGameId", "12345")]
    [InlineData("SteamAppUser", "359320")]
    public void OtherValues_AreNotStartedBySteam(string name, string value)
    {
        Assert.False(SteamLaunch.IsStartedBySteam(Env((name, value))));
    }

    [Fact]
    public void NoSteamVariables_IsNotStartedBySteam()
    {
        Assert.False(SteamLaunch.IsStartedBySteam(Env()));
        Assert.False(SteamLaunch.IsStartedBySteam(new Hashtable()));
    }

    [Fact]
    public void EitherVariable_Suffices()
    {
        Assert.True(SteamLaunch.IsStartedBySteam(Env(("SteamAppId", "0"), ("SteamGameId", "359320"))));
    }

    [Fact]
    public void RemoveVariables_RemovesEverySteamVariableInAnyCasing_KeepsTheRest()
    {
        var env = new Dictionary<string, string?>
        {
            ["PATH"] = @"C:\Windows",
            ["steamappid"] = "359320",
            ["STEAMGAMEID"] = "359320",
            ["SteamOverlayGameId"] = "359320",
            ["SteamClientLaunch"] = "1",
            ["SteamEnv"] = "1",
            ["ENABLE_VK_LAYER_VALVE_steam_overlay_1"] = "1",
            ["TEMP"] = @"C:\Temp",
        };

        SteamLaunch.RemoveVariables(env);

        Assert.Equal(["PATH", "TEMP"], env.Keys.Order());
    }
}
