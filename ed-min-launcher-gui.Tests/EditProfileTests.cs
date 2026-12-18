namespace ed_min_launcher_gui.Tests;

/// <summary>The profile editor's Preferred CMDR save rules (v0.10); no form is created.</summary>
public sealed class EditProfileTests
{
    [Fact]
    public void WithPreferred_None_ClearsTheAccount_KeepsSteamCompatible()
    {
        var profile = new Profile { CmdrIndex = 2, SteamCompatible = true };

        Profile saved = EditProfile.WithPreferred(profile, null);

        Assert.Null(saved.CmdrIndex);
        Assert.False(saved.SteamAccount);
        Assert.True(saved.SteamCompatible);
    }

    [Fact]
    public void WithPreferred_Cmdr_SetsIt()
    {
        Profile saved = EditProfile.WithPreferred(new Profile { SteamAccount = true, SteamCompatible = true }, 4);

        Assert.Equal(4, saved.CmdrIndex);
        Assert.False(saved.SteamAccount);
        Assert.False(saved.SteamCompatible);   // the Steam account set it; an older version would use Steam for the CMDR
        Assert.False(EditProfile.WithPreferred(new Profile { SteamAccount = true, SteamCompatible = true }, null).SteamCompatible);

        Assert.True(EditProfile.WithPreferred(new Profile { CmdrIndex = 1, SteamCompatible = true }, 4).SteamCompatible);   // the user's own tick, kept
        Assert.False(EditProfile.WithPreferred(new Profile(), 4).SteamCompatible);
    }

    [Fact]
    public void WithPreferred_SteamAccount_AlsoSetsSteamCompatible()
    {
        // As v0.4 saved it, so v0.3 uses Steam for it too.
        Profile saved = EditProfile.WithPreferred(new Profile { CmdrIndex = 1 }, LaunchTexts.SteamKey);

        Assert.Null(saved.CmdrIndex);
        Assert.True(saved.SteamAccount);
        Assert.True(saved.SteamCompatible);
        Assert.Equal(LaunchAccount.Steam, LaunchAccount.Preferred(saved));
    }

    [Fact]
    public void WithPreferred_KeepsEverythingElse()
    {
        var profile = new Profile { Id = 7, Name = "HOTAS", Vr = true, BindingsSet = "HOTAS", CompanionAppIds = [1, 2] };

        Assert.Equal(profile with { CmdrIndex = 3 }, EditProfile.WithPreferred(profile, 3));
    }
}
