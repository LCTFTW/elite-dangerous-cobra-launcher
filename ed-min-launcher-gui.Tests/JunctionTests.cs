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

    [Theory]
    [InlineData(OpenHandle.ShareAll)]
    [InlineData(OpenHandle.ShareNone)]
    public void TargetOf_WhileAnotherProgramHasTheLinkOpen_StillReadsIt(uint shareMode)
    {
        // v0.6 opened with no sharing, so a folder open in Explorer made our own junction look foreign.
        using var temp = new TempFolder();
        string target = temp.Dir("set");
        string link = temp.File("Bindings");
        Junction.Create(link, target);

        using (OpenHandle.Hold(link, shareMode))
        {
            Assert.True(Junction.IsJunction(link));
            Assert.Equal(target, Junction.TargetOf(link));
        }
    }

    [Fact]
    public void ParseMountPoint_ReadsWellFormedData()
    {
        Assert.Equal(@"C:\sets\HOTAS", Junction.ParseMountPoint(Junction.MountPointData(@"C:\sets\HOTAS")));
    }

    [Fact]
    public void ParseMountPoint_RejectsMalformedData()
    {
        byte[] good = Junction.MountPointData(@"C:\sets\HOTAS");

        Assert.Null(Junction.ParseMountPoint([]));
        Assert.Null(Junction.ParseMountPoint(good.AsSpan(0, 12)));
        // Cut off inside the path: the length points past the returned bytes.
        Assert.Null(Junction.ParseMountPoint(good.AsSpan(0, good.Length / 2)));

        byte[] wrongTag = (byte[])good.Clone();
        wrongTag[0] = 0x0C; // IO_REPARSE_TAG_SYMLINK's low byte
        Assert.Null(Junction.ParseMountPoint(wrongTag));

        byte[] hugeLength = (byte[])good.Clone();
        hugeLength[10] = 0xFE;
        hugeLength[11] = 0xFF;
        Assert.Null(Junction.ParseMountPoint(hugeLength));

        byte[] oddOffset = (byte[])good.Clone();
        oddOffset[8] = 1;
        Assert.Null(Junction.ParseMountPoint(oddOffset));
    }

    [Fact]
    public void ParseMountPoint_IgnoresVolumeMountPoints()
    {
        Assert.Null(Junction.ParseMountPoint(Junction.MountPointData(@"Volume{01234567-89ab-cdef-0123-456789abcdef}\")));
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
