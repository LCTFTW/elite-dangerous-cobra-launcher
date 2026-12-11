namespace ed_min_launcher_gui;

/// <summary>
/// The swap around each run for one options kind, without UI (v0.7, decision B1): recovery at startup, linking the
/// profile's set in before a run, the wait that puts the game's own folder back once Elite has closed, and recovery
/// when the GUI closes. Call from the UI thread, except <see cref="SwapForRun"/>, which belongs on a worker thread.
/// </summary>
internal sealed class OptionsSwapRunner
{
    private readonly Action<string> log;
    private readonly TimeSpan poll;

    /// <summary>Cancels the pending "restore when Elite has closed" wait (a newer swap or closing the GUI).</summary>
    private CancellationTokenSource? restoreCts;

    /// <param name="poll">How often the restore wait checks whether Elite still runs.</param>
    public OptionsSwapRunner(OptionsSwap swap, Action<string> log, TimeSpan? poll = null)
    {
        Swap = swap;
        this.log = log;
        this.poll = poll ?? TimeSpan.FromSeconds(5);
    }

    public OptionsSwap Swap { get; }

    public OptionsKind Kind => Swap.Kind;

    /// <summary>Raised on the caller's thread when a restore wait has finished (not when it was cancelled).</summary>
    public event Action? Restored;

    /// <summary>
    /// Puts the game's own folder back if an earlier run left a set linked in (GUI closed or crashed while the
    /// game ran). If Elite is still running, starts the wait for it.
    /// </summary>
    public async Task RecoverAtStartupAsync()
    {
        OptionsState state = await Task.Run(() =>
        {
            Swap.Recover(this.log);
            return Swap.GetState();
        });

        if (state is OptionsState.Swapped or OptionsState.OriginalMissing)
        {
            _ = StartRestore();
        }
    }

    /// <summary>
    /// Before a run, on a worker thread: links the profile's set in, or for a profile without one only puts back
    /// a leftover swap. Returns whether a set was linked in (then call <see cref="StartRestore"/> after the run).
    /// </summary>
    public bool SwapForRun(Profile profile)
    {
        string set = profile.OptionsSet(Kind);
        if (set.Length > 0)
        {
            return Swap.SwapIn(set, this.log);
        }

        Swap.Recover(this.log);
        return false;
    }

    /// <summary>
    /// Restores the game's own folder once no Elite runs. Replaces an older wait (its swap is gone). The task ends
    /// when the wait is over; callers normally don't await it.
    /// </summary>
    public async Task StartRestore()
    {
        this.restoreCts?.Cancel();
        using var cts = new CancellationTokenSource();
        this.restoreCts = cts;
        await Swap.RestoreWhenGameClosedAsync(this.poll, this.log, cts.Token);
        if (this.restoreCts == cts)
        {
            this.restoreCts = null;
        }

        // Cancelled means the window is closing or a newer wait took over.
        if (!cts.IsCancellationRequested)
        {
            Restored?.Invoke();
        }
    }

    /// <summary>
    /// When the GUI closes. Normally the wait has already restored the game's folder. If not and Elite has closed,
    /// do it now; if Elite still runs, the next start of the GUI finishes it.
    /// </summary>
    /// <remarks>
    /// If the restore wait is putting the folder back at this moment (on the thread pool since v0.8), this blocks until
    /// it's done. That's on purpose: the process ends after the window closes, and a copy cut off halfway would leave
    /// the game's folder or a set incomplete. It takes as long as copying one set.
    /// </remarks>
    public void RecoverOnClose()
    {
        this.restoreCts?.Cancel();
        if (Swap.GetState() != OptionsState.Normal)
        {
            Swap.Recover(this.log);
        }
    }
}
