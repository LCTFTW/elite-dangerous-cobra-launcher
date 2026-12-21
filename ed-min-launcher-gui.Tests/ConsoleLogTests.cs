namespace ed_min_launcher_gui.Tests;

public sealed class ConsoleLogTests
{
    private static string ReadShared(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    [Fact]
    public void Write_CreatesTheFolderAndAppends()
    {
        using var temp = new TempFolder();
        string folder = Path.Combine(temp.Path, "exe", ConsoleLog.FolderName);
        using var log = new ConsoleLog([folder]);

        Assert.Null(log.Write("first\r\n"));
        Assert.Null(log.Write("second"));

        Assert.Equal(folder, log.FolderInUse);
        // Readable while the GUI still has it open.
        Assert.Equal("first\r\nsecond", ReadShared(Path.Combine(folder, ConsoleLog.FileName)));
    }

    [Fact]
    public void Write_AppendsToTheFileOfAnEarlierRun()
    {
        using var temp = new TempFolder();
        using (var first = new ConsoleLog([temp.Path]))
        {
            first.Write("run 1\n");
        }

        using (var second = new ConsoleLog([temp.Path]))
        {
            second.Write("run 2\n");
        }

        Assert.Equal("run 1\nrun 2\n", temp.Read(ConsoleLog.FileName));
    }

    [Fact]
    public void Write_HasNoBom()
    {
        using var temp = new TempFolder();
        using (var log = new ConsoleLog([temp.Path]))
        {
            log.Write("ü");
        }

        Assert.Equal([0xC3, 0xBC], File.ReadAllBytes(temp.File(ConsoleLog.FileName)));
    }

    [Fact]
    public void Write_PastTheLimit_MovesTheFileToOldAndStartsANewOne()
    {
        using var temp = new TempFolder();
        temp.Write(ConsoleLog.OldFileName, "older run");
        using (var log = new ConsoleLog([temp.Path], maxBytes: 10))
        {
            Assert.Null(log.Write("12345"));
            Assert.Null(log.Write("67890\n"));   // 11 bytes: rotated
            Assert.Null(log.Write("next"));
        }

        Assert.Equal("1234567890\n", temp.Read(ConsoleLog.OldFileName));
        Assert.Equal("next", temp.Read(ConsoleLog.FileName));
    }

    [Fact]
    public void TwoWindows_OnTheSameFile_BothAppendWithoutOverwriting()
    {
        using var temp = new TempFolder();
        using var first = new ConsoleLog([temp.Path]);
        using var second = new ConsoleLog([temp.Path]);

        Assert.Null(first.Write("a1 "));
        Assert.Null(second.Write("b1 "));
        Assert.Null(first.Write("a2 "));
        Assert.Null(second.Write("b2"));

        Assert.Equal("a1 b1 a2 b2", ReadShared(temp.File(ConsoleLog.FileName)));
    }

    [Fact]
    public void Rotate_WhileAnotherWindowHasTheFileOpen_StillRotates()
    {
        using var temp = new TempFolder();
        using var other = new ConsoleLog([temp.Path]);
        other.Write("other ");
        using var log = new ConsoleLog([temp.Path], maxBytes: 10);

        Assert.Null(log.Write("1234567890"));   // past the limit: moved while the other window holds it
        Assert.Null(log.Write("next"));

        Assert.Equal("other 1234567890", ReadShared(temp.File(ConsoleLog.OldFileName)));
        Assert.Equal("next", ReadShared(temp.File(ConsoleLog.FileName)));
    }

    [Fact]
    public void Write_AfterAnotherWindowRotated_GoesToTheNewFile_AndKeepsTheOldLog()
    {
        using var temp = new TempFolder();
        using var first = new ConsoleLog([temp.Path], maxBytes: 10);
        using var second = new ConsoleLog([temp.Path], maxBytes: 10);
        Assert.Null(second.Write("b1 "));
        Assert.Null(first.Write("a1234567890"));   // rotates; the second window's handle is on the old file now

        Assert.Null(second.Write("b2 "));
        Assert.Null(first.Write("a2"));

        Assert.Equal("b1 a1234567890", ReadShared(temp.File(ConsoleLog.OldFileName)));
        Assert.Equal("b2 a2", ReadShared(temp.File(ConsoleLog.FileName)));
    }

    [Fact]
    public void Write_AfterAnotherWindowRotated_StaysInTheFallbackFolder_WithoutASecondNotice()
    {
        using var temp = new TempFolder();
        temp.Write("blocker", "a file, so no folder can be created under it");
        string blocked = Path.Combine(temp.File("blocker"), ConsoleLog.FolderName);
        string fallback = temp.Dir("fallback");
        using var first = new ConsoleLog([fallback], maxBytes: 10);
        using var second = new ConsoleLog([blocked, fallback], maxBytes: 10);
        Assert.NotNull(second.Write("b1 "));
        Assert.Null(first.Write("a1234567890"));
        File.Delete(temp.File("blocker"));   // the first folder would work now

        Assert.Null(second.Write("b2"));

        Assert.Equal(fallback, second.FolderInUse);
        Assert.Equal("b2", ReadShared(Path.Combine(fallback, ConsoleLog.FileName)));
    }

    [Fact]
    public void Rotate_WhileAnIdleWindowHoldsTheOldFile_KeepsGrowing_AndLosesNothing()
    {
        using var temp = new TempFolder();
        using var first = new ConsoleLog([temp.Path], maxBytes: 10);
        using var second = new ConsoleLog([temp.Path], maxBytes: 10);
        Assert.Null(second.Write("b1 "));
        Assert.Null(first.Write("a1234567890"));
        // Windows doesn't replace console.old.log while the second window still has it open.
        Assert.StartsWith("Console log: couldn't start a new log file", first.Write("c1234567890"));

        Assert.Equal("b1 a1234567890", ReadShared(temp.File(ConsoleLog.OldFileName)));
        Assert.Equal("c1234567890", ReadShared(temp.File(ConsoleLog.FileName)));
        Assert.Null(first.Write(" c2"));
        Assert.Equal("c1234567890 c2", ReadShared(temp.File(ConsoleLog.FileName)));
    }

    [Fact]
    public void Rotate_WhenTheMoveFails_KeepsAppendingAndSaysSoOnce()
    {
        using var temp = new TempFolder();
        temp.Dir(ConsoleLog.OldFileName);   // a folder in the way: the move can't replace it
        using var log = new ConsoleLog([temp.Path], maxBytes: 10);

        string? notice = log.Write("1234567890");
        Assert.NotNull(notice);
        Assert.StartsWith("Console log: couldn't start a new log file", notice);
        Assert.Null(log.Write(" more"));
        Assert.Null(log.Write(" and more"));

        Assert.Equal("1234567890 more and more", ReadShared(temp.File(ConsoleLog.FileName)));
    }

    [Fact]
    public void Write_FallsBackToTheNextFolder_AndSaysSoOnce()
    {
        using var temp = new TempFolder();
        temp.Write("blocker", "a file, so no folder can be created under it");
        string blocked = Path.Combine(temp.File("blocker"), ConsoleLog.FolderName);
        string fallback = temp.Dir("fallback");
        using var log = new ConsoleLog([blocked, fallback]);

        string? notice = log.Write("text");

        Assert.NotNull(notice);
        Assert.Contains(blocked, notice);
        Assert.Contains("Writing to " + fallback, notice);
        Assert.Null(log.Write(" more"));
        Assert.Equal(fallback, log.FolderInUse);
        Assert.Equal("text more", ReadShared(Path.Combine(fallback, ConsoleLog.FileName)));
    }

    [Fact]
    public void Write_WhenNoFolderWorks_TurnsItselfOffWithoutThrowing()
    {
        using var temp = new TempFolder();
        temp.Write("blocker", "x");
        string blocked = Path.Combine(temp.File("blocker"), "logs");
        using var log = new ConsoleLog([blocked]);

        string? notice = log.Write("text");

        Assert.NotNull(notice);
        Assert.StartsWith("Console log off for this run", notice);
        Assert.Null(log.Write("more"));
        Assert.Null(log.FolderInUse);
    }

    [Fact]
    public void Close_ThenWrite_ReopensAndAppends()
    {
        using var temp = new TempFolder();
        using var log = new ConsoleLog([temp.Path]);
        log.Write("a");
        log.Close();
        Assert.Equal("a", temp.Read(ConsoleLog.FileName));

        log.Write("b");
        log.Close();
        Assert.Equal("ab", temp.Read(ConsoleLog.FileName));
    }

    [Fact]
    public void Write_EmptyText_DoesNotCreateAFile()
    {
        using var temp = new TempFolder();
        using var log = new ConsoleLog([temp.Path]);

        Assert.Null(log.Write(""));

        Assert.Empty(temp.FileNames());
    }

    [Fact]
    public void FolderToShow_PrefersTheFolderInUse_ThenAnExistingLog_ThenTheFirstThatCanBeCreated()
    {
        using var temp = new TempFolder();
        string first = Path.Combine(temp.Path, "first");
        string second = temp.Dir("second");

        Assert.Equal(first, new ConsoleLog([first, second]).FolderToShow());

        File.WriteAllText(Path.Combine(second, ConsoleLog.FileName), "old");
        Directory.Delete(first);
        Assert.Equal(second, new ConsoleLog([first, second]).FolderToShow());

        temp.Write("blocker", "x");
        string blocked = Path.Combine(temp.File("blocker"), "logs");
        Assert.Null(new ConsoleLog([blocked]).FolderToShow());
    }
}
