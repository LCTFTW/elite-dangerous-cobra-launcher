using System.Diagnostics;

namespace ed_min_launcher_gui.Tests;

/// <summary>
/// <see cref="ProcessTree.RunningCreatedOf"/> against a temp copy of FakeLauncher (docs/decisions/v0.11.md): an exited
/// process that a handle keeps open still has its creation time, and must not count as running (v0.11).
/// </summary>
public sealed class ProcessAliveTests : IDisposable
{
    private readonly FakeLauncherCopy fake = new();

    public void Dispose() => this.fake.Dispose();

    [Fact(Timeout = 30_000)]
    public async Task ExitedProcess_HeldOpen_IsNotRunning()
    {
        // The Process object holds a handle until it's disposed, like another program holding one would.
        using Process process = start(this.fake.ScriptArgs("exit 0"));
        await process.WaitForExitAsync(TestContext.Current.CancellationToken);

        Assert.NotNull(ProcessTree.CreatedOf(process.Id));
        Assert.Null(ProcessTree.RunningCreatedOf(process.Id));
        Assert.False(CompanionTracker.AnyAlive([new ProcessNode(process.Id, ProcessTree.CreatedOf(process.Id)!.Value)]));
    }

    [Fact]
    public void RunningProcess_IsRunning()
    {
        using Process process = start(this.fake.ScriptArgs("wait"));

        long? created = ProcessTree.RunningCreatedOf(process.Id);

        Assert.NotNull(created);
        Assert.Equal(ProcessTree.CreatedOf(process.Id), created);
        Assert.True(CompanionTracker.AnyAlive([new ProcessNode(process.Id, created.Value)]));
    }

    private Process start(string[] args)
    {
        var psi = new ProcessStartInfo(this.fake.ExePath) { UseShellExecute = false, CreateNoWindow = true };
        foreach (string arg in args)
        {
            psi.ArgumentList.Add(arg);
        }

        return Process.Start(psi) ?? throw new InvalidOperationException("The fake didn't start.");
    }
}
