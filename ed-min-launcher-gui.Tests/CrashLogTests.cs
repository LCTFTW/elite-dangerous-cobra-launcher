namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="CrashLog"/> and <see cref="RecentLines"/>, writing only to temp folders.</summary>
public sealed class CrashLogTests : IDisposable
{
    private readonly TempFolder temp = new();

    public void Dispose() => this.temp.Dispose();

    private static Exception thrown()
    {
        try
        {
            try
            {
                throw new IOException("inner problem");
            }
            catch (IOException inner)
            {
                throw new InvalidOperationException("outer problem", inner);
            }
        }
        catch (InvalidOperationException ex)
        {
            return ex;
        }
    }

    [Fact]
    public void Text_TimeVersionExceptionInnerAndLines()
    {
        string text = CrashLog.Text(new DateTimeOffset(2026, 12, 19, 14, 5, 9, TimeSpan.FromHours(1)), "v0.12.0", thrown(), ["first", "second"]);

        Assert.StartsWith("==== 2026-12-19 14:05:09 +01:00 | " + AppTitle.Name + " v0.12.0 | ", text);
        Assert.Contains("System.InvalidOperationException: outer problem", text);
        Assert.Contains("System.IO.IOException: inner problem", text);
        Assert.Contains(nameof(thrown), text); // the stack trace
        Assert.Contains("Last console lines (2):" + Environment.NewLine + "  first" + Environment.NewLine + "  second" + Environment.NewLine, text);
    }

    [Fact]
    public void Text_NoException_NoVersion()
    {
        string text = CrashLog.Text(DateTimeOffset.Now, "", null, []);
        Assert.Contains("(dev build)", text);
        Assert.Contains("Unknown error (no exception given).", text);
        Assert.Contains("Last console lines (0):", text);
    }

    [Fact]
    public void Write_Appends_CreatesTheFolder()
    {
        string folder = this.temp.File("data");

        string? path = CrashLog.Write(folder, "one\n");
        Assert.Equal(Path.Combine(folder, CrashLog.FileName), path);
        Assert.Equal(path, CrashLog.Write(folder, "two\n"));
        Assert.Equal("one\ntwo\n", File.ReadAllText(path!));
    }

    [Fact]
    public void Write_NoFolderOrBadFolder_NullNeverThrows()
    {
        Assert.Null(CrashLog.Write(null, "x"));
        Assert.Null(CrashLog.Write("", "x"));
        this.temp.Write("file", "not a folder");
        Assert.Null(CrashLog.Write(this.temp.File("file"), "x"));
        Assert.Null(CrashLog.Write("bad\0name", "x"));
    }

    [Fact]
    public void Recent_KeepsTheLastLines_CarriageReturnEndsALine_UnfinishedLast()
    {
        var recent = new RecentLines(3);
        recent.Feed("a\r\nb\n\nc\rd");
        recent.Feed("e\nf");

        Assert.Equal(["c", "de", "f"], recent.Snapshot());
    }

    [Fact]
    public void Recent_Empty() => Assert.Empty(new RecentLines(5).Snapshot());

    [Theory]
    [InlineData("Boom", @"C:\data\gui_crash.log", "Boom|The details were saved to C:\\data\\gui_crash.log. Attach that file to a bug report (check it for personal details first).")]
    [InlineData(null, null, "Unknown error.|The details couldn't be saved to gui_crash.log.")]
    public void Message(string? message, string? saved, string expected) =>
        Assert.Equal(expected.Replace("|", Environment.NewLine + Environment.NewLine), Program.CrashMessage(message, saved));
}
