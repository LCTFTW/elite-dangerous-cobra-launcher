using System.Text;

namespace ed_min_launcher_gui.Tests;

/// <summary><see cref="LauncherProcess"/> against a temp copy of FakeLauncher (docs/decisions/v0.11.md).</summary>
public sealed class LauncherProcessTests : IDisposable
{
    private const int TimeoutMs = 30_000;

    private readonly FakeLauncherCopy fake = new();
    private readonly object gate = new();
    private readonly StringBuilder console = new();
    private readonly StringBuilder log = new();

    public void Dispose() => this.fake.Dispose();

    private LauncherProcess create(string[] args, bool hideTokens = false)
    {
        var process = new LauncherProcess(this.fake.ExePath, args, hideTokens);
        process.Output += (consoleText, logText) =>
        {
            lock (this.gate)
            {
                this.console.Append(consoleText);
                this.log.Append(logText);
            }
        };
        return process;
    }

    private string Console
    {
        get
        {
            lock (this.gate)
            {
                return this.console.ToString();
            }
        }
    }

    private string Log
    {
        get
        {
            lock (this.gate)
            {
                return this.log.ToString();
            }
        }
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Run_PassesArgumentsAsGiven_ShowsOutputInOrder_AndReturnsTheExitCode()
    {
        string script = this.fake.Script("out first", "err on stderr", "out second", "exit 3");
        LauncherProcess process = create(["/frontier", "my alias", "say \"hi\"", "--fake-script", script]);

        int? exitCode = await process.RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(3, exitCode);
        Assert.False(process.WasLoginRequired);
        string text = Console;
        Assert.Contains("ARGS: /frontier|my alias|say \"hi\"|--fake-script|" + script + Environment.NewLine, text);
        Assert.Contains("on stderr" + Environment.NewLine, text);
        int args = text.IndexOf("ARGS:", StringComparison.Ordinal);
        int first = text.IndexOf("first", StringComparison.Ordinal);
        int second = text.IndexOf("second", StringComparison.Ordinal);
        Assert.True(args < first && first < second, text);
        Assert.Equal(text.Length, Log.Length);   // nothing to mask: the log gets the same text
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Run_WithoutScript_ExitsZero()
    {
        int? exitCode = await create([]).RunAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, exitCode);
        Assert.Equal("ARGS: " + Environment.NewLine, Console);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task LoginPromptWithoutNewline_IsShown_AndKillsTheProcess()
    {
        LauncherProcess process = create(this.fake.ScriptArgs("out Logging in", "outn Username (Email): ", "readkey", "out after the prompt"));

        await process.RunAsync(TestContext.Current.CancellationToken);

        Assert.True(process.WasLoginRequired);
        Assert.EndsWith("Username (Email): ", Console);
        Assert.DoesNotContain("after the prompt", Console);
        Assert.Equal(0, this.fake.RunningCountAfterExit());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Stdin_IsLeftOpen_SoAReadBlocksInsteadOfReadingEndOfInput()
    {
        // min-ed-launcher would carry on with an empty login at end of input; the GUI never writes to stdin.
        LauncherProcess process = create(this.fake.ScriptArgs("readkey", "out read past stdin"));
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancel.CancelAfter(TimeSpan.FromSeconds(1));

        await process.RunAsync(cancel.Token);

        Assert.DoesNotContain("read past stdin", Console);
        Assert.False(process.WasLoginRequired);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task Cancel_KillsTheProcess()
    {
        LauncherProcess process = create(this.fake.ScriptArgs("out started", "wait"));
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancel.CancelAfter(TimeSpan.FromMilliseconds(500));

        await process.RunAsync(cancel.Token);

        Assert.Contains("started", Console);
        Assert.Equal(0, this.fake.RunningCountAfterExit());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AKillThatFails_EndsTheRunAnyway_AndItsLaterOutputIsDropped()
    {
        // Windows refuses the kill (min-ed-launcher running as administrator): stood in for by a kill that does nothing.
        System.Diagnostics.Process? started = null;
        var process = new LauncherProcess(this.fake.ExePath, this.fake.ScriptArgs("out started", "wait"), hideTokens: false)
        {
            StopTimeout = TimeSpan.FromMilliseconds(300),
            KillProcess = p => started = System.Diagnostics.Process.GetProcessById(p.Id),
        };
        int raised = 0;
        process.Output += (_, _) => Interlocked.Increment(ref raised);
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancel.CancelAfter(TimeSpan.FromMilliseconds(500));

        int? exitCode = await process.RunAsync(cancel.Token);

        Assert.Null(exitCode);
        int before = Volatile.Read(ref raised);
        using (started!)
        {
            Assert.False(started!.HasExited);
            started.Kill();
            await started.WaitForExitAsync(TestContext.Current.CancellationToken);
        }

        await Task.Delay(200, TestContext.Current.CancellationToken);
        Assert.Equal(before, Volatile.Read(ref raised));
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AKillThatFails_LeavesStdinOpen_AndItsOutputIsStillRead()
    {
        // The run ends within 3 s (the cancel, the stop, 2 s for the output). Later the fake writes more than a pipe holds,
        // which blocks if nobody reads it, and then reads stdin, which ends it if that was closed.
        string written = this.fake.Temp.File("written.txt");
        string more = string.Join(Environment.NewLine, Enumerable.Repeat("out " + new string('x', 1000), 100));
        System.Diagnostics.Process? started = null;
        var process = new LauncherProcess(this.fake.ExePath, this.fake.ScriptArgs("out started", "sleep 5000", more, "touch " + written, "readkey"), hideTokens: false)
        {
            StopTimeout = TimeSpan.FromMilliseconds(300),
            KillProcess = p => started = System.Diagnostics.Process.GetProcessById(p.Id),
        };
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        cancel.CancelAfter(TimeSpan.FromMilliseconds(500));

        Assert.Null(await process.RunAsync(cancel.Token));
        Assert.False(File.Exists(written));
        GC.Collect();
        GC.WaitForPendingFinalizers();
        while (!File.Exists(written))
        {
            await Task.Delay(50, TestContext.Current.CancellationToken);
        }

        await Task.Delay(500, TestContext.Current.CancellationToken);
        using (started!)
        {
            Assert.False(started!.HasExited);
            started.Kill();
            await started.WaitForExitAsync(TestContext.Current.CancellationToken);
        }
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Tokens_AreAlwaysMaskedInTheLog_AndInTheConsoleWhenHidden(bool hideTokens)
    {
        LauncherProcess process = create(this.fake.ScriptArgs("out x.exe \"ServerToken abc123 def456 \" /novr"), hideTokens);

        await process.RunAsync(TestContext.Current.CancellationToken);

        string masked = "\"ServerToken " + TokenMasker.Mask + " " + TokenMasker.Mask + " \" /novr";
        Assert.Contains(masked, Log);
        Assert.DoesNotContain("abc123", Log);
        if (hideTokens)
        {
            Assert.Contains(masked, Console);
            Assert.DoesNotContain("abc123", Console);
        }
        else
        {
            Assert.Contains("abc123 def456", Console);
        }
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(true)]
    [InlineData(false)]
    public async Task AccountName_IsAlwaysMaskedInTheLog_AndInTheConsoleWhenHidden(bool hideTokens)
    {
        LauncherProcess process = create(this.fake.ScriptArgs("out Logged in via Frontier as John Jameson"), hideTokens);

        await process.RunAsync(TestContext.Current.CancellationToken);

        Assert.Contains("Logged in via Frontier as " + TokenMasker.Mask, Log);
        Assert.DoesNotContain("Jameson", Log);
        Assert.Equal(!hideTokens, Console.Contains("John Jameson", StringComparison.Ordinal));
    }
}
