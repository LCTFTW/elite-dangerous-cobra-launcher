namespace ed_min_launcher_gui.Tests;

/// <summary>Fake, empty login files in a temp folder only. Never looks at the real min-ed-launcher folder.</summary>
public sealed class LoginStatusTests : IDisposable
{
    private readonly TempFolder dir = new();

    public void Dispose() => dir.Dispose();

    private void FakeLogin(string aliasLowerCase) => dir.Write(".frontier-" + aliasLowerCase + ".cred", "");

    [Fact]
    public void ExistingLogin_IsFound()
    {
        FakeLogin("main");

        Assert.True(LoginStatus.HasStoredLogin(dir.Path, "main"));
    }

    [Fact]
    public void AliasIsLowerCased()
    {
        FakeLogin("myalt");

        Assert.True(LoginStatus.HasStoredLogin(dir.Path, "MyAlt"));
    }

    [Fact]
    public void MissingLogin_IsFalse()
    {
        FakeLogin("main");

        Assert.False(LoginStatus.HasStoredLogin(dir.Path, "alt"));
    }

    [Fact]
    public void OldBackupOnly_IsFalse()
    {
        dir.Write(".frontier-main.cred.old", "");

        Assert.False(LoginStatus.HasStoredLogin(dir.Path, "main"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("a/b")]
    [InlineData("a\\b")]
    [InlineData("a:b")]
    [InlineData("a\0b")]
    public void EmptyOrInvalidAlias_IsFalse(string alias)
    {
        Assert.False(LoginStatus.HasStoredLogin(dir.Path, alias));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("bad|folder")]
    public void EmptyOrInvalidFolder_IsFalse(string folder)
    {
        Assert.False(LoginStatus.HasStoredLogin(folder, "main"));
    }

    [Fact]
    public void MissingFolder_IsFalse()
    {
        Assert.False(LoginStatus.HasStoredLogin(Path.Combine(dir.Path, "missing"), "main"));
    }

    [Fact]
    public void DoesNotModifyTheFolder()
    {
        FakeLogin("main");
        string[] before = dir.FileNames();

        LoginStatus.HasStoredLogin(dir.Path, "main");
        LoginStatus.HasStoredLogin(dir.Path, "alt");

        Assert.Equal(before, dir.FileNames());
        Assert.Equal("", dir.Read(".frontier-main.cred"));
    }

    [Theory]
    [InlineData(true, "CMDR Jameson [main]")]
    [InlineData(false, "CMDR Jameson [main] (not logged in)")]
    public void Label_AddsSuffixWithoutLogin(bool hasLogin, string expected)
    {
        Assert.Equal(expected, LoginStatus.Label("CMDR Jameson [main]", hasLogin));
    }
}
