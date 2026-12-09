namespace ed_min_launcher_gui.Tests;

/// <summary>Fake game folders in a temp folder only.</summary>
public sealed class ProductFolderTests : IDisposable
{
    private readonly TempFolder dir = new();

    public void Dispose() => dir.Dispose();

    private string Products(string name) => dir.Dir(Path.Combine("Game", "Products", name));

    private string GameDir => Path.Combine(dir.Path, "Game");

    [Theory]
    [InlineData("edo")]
    [InlineData("edh4")]
    [InlineData("EDO")]
    public void Odyssey_SteamFolder_IsFound(string product)
    {
        string expected = Products("elite-dangerous-odyssey-64");
        Products("FORC-FDEV-D-1010");

        Assert.Equal(expected, ProductFolder.Detect(GameDir, product));
    }

    [Fact]
    public void Legacy_SkuFolder_IsFound_LikeTheOwnersSteamInstall()
    {
        Products("elite-dangerous-odyssey-64");
        string expected = Products("FORC-FDEV-D-1010");

        Assert.Equal(expected, ProductFolder.Detect(GameDir, "edh"));
    }

    [Fact]
    public void KnownNames_AreTriedInOrder()
    {
        Products("FORC-FDEV-DO-38-IN-40");
        string sku = Products("FORC-FDEV-DO-1000");

        Assert.Equal(sku, ProductFolder.Detect(GameDir, "edo"));
    }

    [Fact]
    public void Redirect_FirstExistingListedFolder_Wins_OverThePlainFolder()
    {
        Products("elite-dangerous-odyssey-64");
        string elsewhere = dir.Dir("Elsewhere");
        Directory.CreateDirectory(Path.Combine(GameDir, "Products"));
        File.WriteAllLines(Path.Combine(GameDir, "Products", "elite-dangerous-odyssey-64.rdr"),
            ["", Path.Combine(dir.Path, "Missing"), "  " + elsewhere + "  "]);

        Assert.Equal(elsewhere, ProductFolder.Detect(GameDir, "edo"));
    }

    [Fact]
    public void Redirect_WithNoExistingTarget_FallsBackToTheFolder()
    {
        string plain = Products("elite-dangerous-odyssey-64");
        File.WriteAllText(Path.Combine(GameDir, "Products", "elite-dangerous-odyssey-64.rdr"), Path.Combine(dir.Path, "Missing"));

        Assert.Equal(plain, ProductFolder.Detect(GameDir, "edo"));
    }

    [Fact]
    public void Redirect_RelativeLine_IsUnderProducts()
    {
        string target = Products("moved");
        File.WriteAllText(Path.Combine(GameDir, "Products", "FORC-FDEV-D-1010.rdr"), "moved");

        Assert.Equal(target, ProductFolder.Detect(GameDir, "edh"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("xyz")]
    public void UnknownProduct_GivesNull(string? product)
    {
        Products("elite-dangerous-odyssey-64");

        Assert.Null(ProductFolder.Detect(GameDir, product));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("  ")]
    public void BlankGameDir_GivesNull(string? gameDir) => Assert.Null(ProductFolder.Detect(gameDir, "edo"));

    [Fact]
    public void NothingOnDisk_GivesNull() => Assert.Null(ProductFolder.Detect(GameDir, "edh"));

    [Fact]
    public void Resolve_OverrideWins_EvenIfMissing()
    {
        Products("elite-dangerous-odyssey-64");
        string custom = Path.Combine(dir.Path, "Custom");

        Assert.Equal(custom, ProductFolder.Resolve(" " + custom + " ", GameDir, "edo"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    public void Resolve_BlankOverride_Detects(string? overrideDir)
    {
        string expected = Products("elite-dangerous-odyssey-64");

        Assert.Equal(expected, ProductFolder.Resolve(overrideDir, GameDir, "edo"));
    }
}
