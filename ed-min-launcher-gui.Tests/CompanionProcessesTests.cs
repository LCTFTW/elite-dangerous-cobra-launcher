using System.ComponentModel;
using System.Runtime.InteropServices;

namespace ed_min_launcher_gui.Tests;

/// <summary>The matcher and messages: injected process lists, no real processes are listed or started.</summary>
public sealed class CompanionProcessesTests
{
    private const string Exe = @"C:\Apps\EDMC\EDMarketConnector.exe";

    [Fact]
    public void SamePath_CaseInsensitive_IsASureMatch()
    {
        ProcessEntry[] list = [new(1, @"c:\apps\edmc\EDMARKETCONNECTOR.EXE", "EDMarketConnector"), new(2, @"C:\Other\x.exe", "x")];

        List<ProcessEntry> all = CompanionProcesses.Matching(Exe, list, out List<ProcessEntry> sure);

        Assert.Equal([1], all.Select(p => p.Id));
        Assert.Equal([1], sure.Select(p => p.Id));
        Assert.True(CompanionProcesses.IsRunning(Exe, list));
    }

    [Fact]
    public void RelativeSegments_AreNormalised()
    {
        ProcessEntry[] list = [new(1, @"C:\Apps\EDMC\..\EDMC\EDMarketConnector.exe", "EDMarketConnector")];

        Assert.True(CompanionProcesses.IsRunning(Exe, list));
    }

    [Fact]
    public void SameNameElsewhere_WithKnownPath_IsNotAMatch()
    {
        ProcessEntry[] list = [new(1, @"D:\Copy\EDMarketConnector.exe", "EDMarketConnector")];

        Assert.False(CompanionProcesses.IsRunning(Exe, list));
    }

    [Fact]
    public void UnreadablePath_WithSameName_CountsAsRunning_ButIsNotSure()
    {
        ProcessEntry[] list = [new(7, null, "edmarketconnector"), new(8, null, "other")];

        List<ProcessEntry> all = CompanionProcesses.Matching(Exe, list, out List<ProcessEntry> sure);

        Assert.Equal([7], all.Select(p => p.Id));
        Assert.Empty(sure);
        Assert.True(CompanionProcesses.IsRunning(Exe, list));
    }

    [Fact]
    public void NothingMatching_IsNotRunning()
    {
        Assert.False(CompanionProcesses.IsRunning(Exe, []));
        Assert.False(CompanionProcesses.IsRunning(Exe, [new(1, @"C:\Windows\explorer.exe", "explorer")]));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void BlankExePath_MatchesNothing(string exe) =>
        Assert.False(CompanionProcesses.IsRunning(exe, [new(1, null, ""), new(2, @"C:\x.exe", "x")]));

    [Theory]
    [InlineData(0, 0, "Failed to close EDMC: not running.")]
    [InlineData(2, 1, "Failed to close EDMC: 1 of 2 process(es) still running (see above).")]
    [InlineData(1, 0, "Closed EDMC.")]
    [InlineData(3, 0, "Closed EDMC (3 processes).")]
    public void CloseResult_Message(int found, int left, string expected) =>
        Assert.Equal(expected, new CloseResult(found, left).Message("EDMC"));
}

/// <summary>Starting and closing for real, with a private copy of FakeLauncher as the companion app.</summary>
public sealed class CompanionProcessesRunTests : IDisposable
{
    private const int TimeoutMs = 60_000;

    private readonly FakeLauncherCopy fake = new();
    private readonly System.Text.StringBuilder output = new();

    public void Dispose() => this.fake.Dispose();

    private CompanionApp App => new() { Id = 1, Name = "Tool", Path = this.fake.ExePath };

    private string Output
    {
        get
        {
            lock (this.output)
            {
                return this.output.ToString();
            }
        }
    }

    private readonly System.Text.StringBuilder logFile = new();

    private void Append(string text, string logText)
    {
        lock (this.output)
        {
            this.logFile.Append(logText);
        }

        Append(text);
    }

    private void Append(string text)
    {
        lock (this.output)
        {
            this.output.Append(text);
        }
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RunPreLaunch_PrefixesTheOutput_AndReturnsTheExitCode()
    {
        int? code = await CompanionProcesses.RunPreLaunchAsync(App, this.fake.ScriptArgs("out hello", "readkey", "exit 3"), hideTokens: true, Append,
            TestContext.Current.CancellationToken);

        Assert.Equal(3, code);
        Assert.Contains("[Tool] hello", Output);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RunPreLaunch_IsAlwaysMaskedInTheLog_AndInTheConsoleWhenHidden(bool hideTokens)
    {
        // A made-up Steam ID.
        await CompanionProcesses.RunPreLaunchAsync(App, this.fake.ScriptArgs("out Caching Steam ID:  76561190000000001", "outn end"), hideTokens, Append,
            TestContext.Current.CancellationToken);

        string log = this.logFile.ToString();
        Assert.EndsWith("[Tool] Caching Steam ID:  " + TokenMasker.Mask + Environment.NewLine + "[Tool] end" + Environment.NewLine, log, StringComparison.Ordinal);
        Assert.Equal(hideTokens ? log : log.Replace(TokenMasker.Mask, "76561190000000001", StringComparison.Ordinal), Output);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task RunPreLaunch_Cancelled_KillsTheApp()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        Task<int?> run = CompanionProcesses.RunPreLaunchAsync(App, this.fake.ScriptArgs("out started", "wait"), hideTokens: false, Append, cts.Token);
        while (!Output.Contains("started", StringComparison.Ordinal))
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        await cts.CancelAsync();
        await run;

        Assert.Equal(0, this.fake.RunningCountAfterExit());
        Assert.DoesNotContain("couldn't be stopped", Output);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CloseAll_ClosesEveryInstance()
    {
        Assert.True(CompanionProcesses.StartParallel(App, this.fake.ScriptArgs("wait"), Append, out ProcessNode? first));
        Assert.True(CompanionProcesses.StartParallel(App, this.fake.ScriptArgs("wait"), Append, out _));
        Assert.NotNull(first);

        CloseResult result = await CompanionProcesses.CloseAllAsync([this.fake.ExePath], "Tool", Append)
            .WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new CloseResult(2, 0), result);
        Assert.Equal(0, this.fake.RunningCountAfterExit());
        Assert.Equal(new CloseResult(0, 0), await CompanionProcesses.CloseAllAsync([this.fake.ExePath], "Tool", Append));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CloseAll_ForcedClose_EndsWhatTheAppStarted_ButNotABrowser()
    {
        // The fake has no window to ask, so it's always forced.
        string browser = this.fake.CopyAs("waterfox.exe");
        string helper = this.fake.CopyAs("helper-" + Guid.NewGuid().ToString("N")[..8] + ".exe");
        string wait = this.fake.Script("wait");
        Assert.True(CompanionProcesses.StartParallel(App, this.fake.ScriptArgs($"start {browser}|{wait}", $"start {helper}|{wait}", "wait"), Append, out _));
        await waitForStart(browser);
        await waitForStart(helper);

        CloseResult result = await CompanionProcesses.CloseAllAsync([this.fake.ExePath], "Tool", Append)
            .WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(new CloseResult(1, 0), result);
        Assert.Equal(0, this.fake.RunningCountAfterExit());
        Assert.Equal(0, this.fake.RunningCountAfterExit(exe: helper));
        Assert.Equal(1, this.fake.RunningCount(browser));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AKnownLaunchersProgram_StartedByTheUser_CountsAsRunning_AndIsClosed()
    {
        // The app is added as its launcher; only the program that launcher would start runs, and nothing here started it.
        string program = this.fake.CopyAs("program-" + Guid.NewGuid().ToString("N")[..8] + ".exe");
        var tracker = new CompanionTracker(path => path == this.fake.ExePath ? program : null);
        Assert.False(await tracker.IsRunningAsync(this.fake.ExePath));

        using var started = System.Diagnostics.Process.Start(program, this.fake.ScriptArgs("wait"));
        await waitForStart(program);

        Assert.True(await tracker.IsRunningAsync(this.fake.ExePath));
        Assert.Equal(new CloseResult(1, 0), await CompanionProcesses.CloseAllAsync(tracker.ExePaths(this.fake.ExePath), "Tool", Append)
            .WaitAsync(TestContext.Current.CancellationToken));
        Assert.Equal(0, this.fake.RunningCountAfterExit(exe: program));
    }

    [Fact(Timeout = TimeoutMs)]
    public Task AWebApp_StartedThroughTheBrowsersStub_CountsAsRunning() => UiThread.Run(async () =>
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        CompanionApp app = App with { Path = this.fake.CopyAs("msedge_proxy.exe") };
        string browser = this.fake.CopyAs("waterfox.exe");
        string wait = this.fake.Script("wait");
        var tracker = new CompanionTracker(_ => null);
        Assert.True(CompanionProcesses.StartParallel(app, this.fake.ScriptArgs($"start {browser}|{wait}"), Append, out ProcessNode? root));
        tracker.Track(app.Path, root!.Value);
        while (tracker.For(app.Path).Count < 2)
        {
            await Task.Delay(50, token);
        }

        Assert.Equal(0, this.fake.RunningCountAfterExit(exe: app.Path));
        Assert.True(await tracker.IsRunningAsync(app.Path));
        tracker.Stop();
    });

    [Fact]
    public void KillAndFollow_AlsoKillsWhatWasStartedDuringTheKills_ButNotForever()
    {
        ProcessNode root = new(1, 10), helper = new(2, 20), late = new(3, 30);
        var killed = new List<ProcessNode>();
        CompanionProcesses.KillAndFollow(root, tree => killed.Count == 0 ? [root, helper] : [root, helper, late], killed.Add);
        Assert.Equal([root, helper, late], killed);

        // Something that can't be killed and starts a new one each time.
        killed.Clear();
        CompanionProcesses.KillAndFollow(root, tree => [.. tree, new ProcessNode(tree.Count + 1, 40)], killed.Add);
        Assert.InRange(killed.Count, 2, 20);
    }

    private async Task waitForStart(string exe)
    {
        while (this.fake.RunningCount(exe) == 0)
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }
    }

    [Fact]
    public async Task ExitOrDenied_AccessDenied_PollsUntilItExits_OrTheTimeIsUp()
    {
        CancellationToken token = TestContext.Current.CancellationToken;
        int polls = 0;
        await CompanionProcesses.ExitOrDenied(Task.FromException(new Win32Exception(5)), () => ++polls == 3, token);
        Assert.Equal(3, polls);

        await CompanionProcesses.ExitOrDenied(Task.FromException(new InvalidOperationException()), () => false, token);

        using var timeout = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CompanionProcesses.ExitOrDenied(Task.FromException(new Win32Exception(5)), () => false, timeout.Token));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => CompanionProcesses.ExitOrDenied(Task.FromCanceled(new CancellationToken(true)), () => true, token));
    }
}

public sealed class LinePrefixerTests
{
    [Fact]
    public void EveryLine_GetsThePrefix_AcrossChunks()
    {
        var p = new LinePrefixer("[A] ");

        string text = p.Feed("one\r\ntw") + p.Feed("o\n") + p.Feed("\nthree") + p.Flush();

        Assert.Equal("[A] one\r\n[A] two\n\n[A] three" + Environment.NewLine, text);
    }

    [Fact]
    public void CarriageReturn_EndsALine()
    {
        var p = new LinePrefixer("> ");

        Assert.Equal("> 10%\r> 20%\r\n", p.Feed("10%\r20%\r\n"));
        Assert.Equal("", p.Flush());
    }

    [Fact]
    public void EmptyStream_GivesNothing()
    {
        var p = new LinePrefixer("> ");

        Assert.Equal("", p.Feed(""));
        Assert.Equal("", p.Flush());
    }
}

public sealed class PrefixedStreamsTests
{
    private static readonly string NL = Environment.NewLine;

    [Fact]
    public void OtherStream_EndsAnUnfinishedLine_First()
    {
        var s = new PrefixedStreams("[A] ", 2);

        string text = s.Feed(0, "Progress: ") + s.Feed(1, "error\n") + s.Feed(0, "50%\n");

        Assert.Equal("[A] Progress: " + NL + "[A] error\n[A] 50%\n", text);
    }

    [Fact]
    public void SameStream_ContinuesItsLine()
    {
        var s = new PrefixedStreams("[A] ", 2);

        Assert.Equal("[A] one two\n", s.Feed(0, "one ") + s.Feed(0, "two\n"));
    }

    [Fact]
    public void FinishedLines_AreNotEndedAgain()
    {
        var s = new PrefixedStreams("[A] ", 2);

        Assert.Equal("[A] out\n[A] err\n", s.Feed(0, "out\n") + s.Feed(1, "err\n"));
    }

    [Fact]
    public void Flush_EndsOnlyThatStreamsLine()
    {
        var s = new PrefixedStreams("[A] ", 2);

        Assert.Equal("[A] out", s.Feed(0, "out"));
        Assert.Equal("", s.Flush(1));
        Assert.Equal(NL, s.Flush(0));
        Assert.Equal("[A] err\n", s.Feed(1, "err\n"));
    }

    [Fact]
    public void EmptyChunk_DoesntEndTheOtherLine()
    {
        var s = new PrefixedStreams("[A] ", 2);

        Assert.Equal("[A] out", s.Feed(0, "out"));
        Assert.Equal("", s.Feed(1, ""));
        Assert.Equal(" more\n", s.Feed(0, " more\n"));
    }
}


public sealed class WindowsArgsTests
{
    [Theory]
    [InlineData(new[] { "--update", "--install" }, "--update --install")]
    [InlineData(new[] { @"C:\Program Files\x" }, @"""C:\Program Files\x""")]
    [InlineData(new[] { "" }, @"""""")]
    [InlineData(new[] { @"C:\dir\" }, @"C:\dir\")]
    [InlineData(new[] { @"C:\my dir\" }, @"""C:\my dir\\""")]
    [InlineData(new[] { "say \"hi\"" }, @"""say \""hi\""""")]
    public void Join_QuotesOnlyWhenNeeded(string[] args, string expected) => Assert.Equal(expected, WindowsArgs.Join(args));

    [Theory]
    [InlineData("plain")]
    [InlineData("two words")]
    [InlineData("")]
    [InlineData(@"C:\Program Files\Elite Dangerous\Products\elite-dangerous-odyssey-64")]
    [InlineData(@"trailing\")]
    [InlineData(@"trailing space\ ")]
    [InlineData(@"a\\""b")]
    [InlineData("tab\there")]
    [InlineData(@"\\server\share\")]
    public void Join_RoundTripsThroughTheWindowsParser(string arg)
    {
        string[] args = ["first", arg, "last"];

        // The program name comes first in a real command line, so give the parser one.
        Assert.Equal(args, Parse("prog.exe " + WindowsArgs.Join(args))[1..]);
    }

    private static string[] Parse(string commandLine)
    {
        IntPtr argv = CommandLineToArgvW(commandLine, out int count);
        try
        {
            var result = new string[count];
            for (int i = 0; i < count; i++)
            {
                result[i] = Marshal.PtrToStringUni(Marshal.ReadIntPtr(argv, i * IntPtr.Size))!;
            }

            return result;
        }
        finally
        {
            LocalFree(argv);
        }
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern IntPtr CommandLineToArgvW(string commandLine, out int count);

    [DllImport("kernel32.dll")]
    private static extern IntPtr LocalFree(IntPtr memory);
}
