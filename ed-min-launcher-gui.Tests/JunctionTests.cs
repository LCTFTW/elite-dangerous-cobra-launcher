namespace ed_min_launcher_gui.Tests;

public sealed class JunctionTests
{
    [Fact]
    public void Create_LinksToTheTarget_ReadAndWriteGoThrough()
    {
        using var temp = new TempFolder();
        string target = temp.Dir("set");
        File.WriteAllText(Path.Combine(target, "a.binds"), "A");
        string link = Path.Combine(temp.Path, "Bindings");

        Junction.Create(link, target);

        Assert.True(Junction.IsJunction(link));
        Assert.Equal(target, Junction.TargetOf(link));
        Assert.Equal("A", File.ReadAllText(Path.Combine(link, "a.binds")));
        File.WriteAllText(Path.Combine(link, "b.binds"), "B");
        Assert.Equal("B", File.ReadAllText(Path.Combine(target, "b.binds")));
    }

    [Fact]
    public void Create_ReplacingAFileThroughTheLink_LandsInTheTarget()
    {
        // The game may save via a temp file and a rename; that must still end up in the set.
        using var temp = new TempFolder();
        string target = temp.Dir("set");
        File.WriteAllText(Path.Combine(target, "a.binds"), "old");
        string link = Path.Combine(temp.Path, "Bindings");
        Junction.Create(link, target);

        File.WriteAllText(Path.Combine(link, "a.binds.tmp"), "new");
        File.Move(Path.Combine(link, "a.binds.tmp"), Path.Combine(link, "a.binds"), overwrite: true);

        Assert.Equal("new", File.ReadAllText(Path.Combine(target, "a.binds")));
    }

    [Fact]
    public void Remove_RemovesOnlyTheLink_TargetKeepsItsFiles()
    {
        using var temp = new TempFolder();
        string target = temp.Dir("set");
        File.WriteAllText(Path.Combine(target, "a.binds"), "A");
        temp.Dir(Path.Combine("set", "sub"));
        string link = Path.Combine(temp.Path, "Bindings");
        Junction.Create(link, target);

        Junction.Remove(link);

        Assert.False(Path.Exists(link));
        Assert.Equal("A", File.ReadAllText(Path.Combine(target, "a.binds")));
        Assert.True(Directory.Exists(Path.Combine(target, "sub")));
    }

    [Fact]
    public void Remove_RefusesAPlainFolder()
    {
        using var temp = new TempFolder();
        string folder = temp.Dir("Bindings");
        File.WriteAllText(Path.Combine(folder, "a.binds"), "A");

        Assert.Throws<IOException>(() => Junction.Remove(folder));
        Assert.True(File.Exists(Path.Combine(folder, "a.binds")));
    }

    [Fact]
    public void IsJunction_FalseForPlainFolderFileAndMissingPath()
    {
        using var temp = new TempFolder();
        temp.Write("file.txt", "x");

        Assert.False(Junction.IsJunction(temp.Dir("plain")));
        Assert.False(Junction.IsJunction(temp.File("file.txt")));
        Assert.False(Junction.IsJunction(temp.File("missing")));
        Assert.Null(Junction.TargetOf(temp.File("missing")));
    }

    [Fact]
    public void Create_RefusesAnExistingLinkPathOrAMissingTarget()
    {
        using var temp = new TempFolder();
        string target = temp.Dir("set");
        string existing = temp.Dir("Bindings");

        Assert.Throws<IOException>(() => Junction.Create(existing, target));
        Assert.Throws<IOException>(() => Junction.Create(temp.File("new"), temp.File("no-such-set")));
        Assert.False(Path.Exists(temp.File("new")));
    }

    [Fact]
    public void Create_TrailingSeparatorOnTheTarget_IsIgnored()
    {
        using var temp = new TempFolder();
        string target = temp.Dir("set");
        string link = temp.File("Bindings");

        Junction.Create(link, target + Path.DirectorySeparatorChar);

        Assert.Equal(target, Junction.TargetOf(link));
    }
}
