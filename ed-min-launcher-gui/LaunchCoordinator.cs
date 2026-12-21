using System.Globalization;

namespace ed_min_launcher_gui;

/// <summary>Where a launch is (v0.11: moved here from <see cref="MainForm"/>).</summary>
internal enum LaunchState { Idle, CountingDown, Running, Restarting, Closing }

/// <summary>
/// What <see cref="LaunchCoordinator"/> needs from the window it runs in (v0.11, docs/decisions/v0.11.md): the console
/// and feedback. Called on the UI thread, except <see cref="Append"/>, which process output calls from background threads.
/// </summary>
internal interface ILaunchHost
{
    /// <summary>A line from the GUI itself in the console (and the log file).</summary>
    void Log(string line);

    /// <summary>Text for the console and text for the log file. Any thread.</summary>
    void Append(string text, string logText);

    /// <summary>
    /// Replaces <paramref name="previous"/> at the console's end (console only), or starts a new line with
    /// <paramref name="text"/> if something was written after it.
    /// </summary>
    void ReplaceConsoleTail(string previous, string text);

    /// <summary>Text for the log file only.</summary>
    void WriteLogFile(string text);

    /// <summary>True once the window is disposed or disposing.</summary>
    bool WindowGone { get; }

    /// <summary><see cref="LaunchCoordinator.State"/> or <see cref="LaunchCoordinator.ButtonCountdown"/> changed.</summary>
    void StateChanged();

    /// <summary>A message box: why a launch can't start or stopped.</summary>
    void Notice(string message, string title);

    /// <summary>The auto-close countdown ran out: close the window without asking.</summary>
    void AutoClose();

    /// <summary>The sets were linked in for a run: refresh the set lists.</summary>
    void SetsSwapped();

    /// <summary>Companion apps were started or closed: refresh their status.</summary>
    void CompanionsChanged();

    /// <summary>A launch started or ended: "Start for this launch" is available while one runs.</summary>
    void LaunchActiveChanged(bool active);
}

/// <summary>
/// Runs a launch without UI (v0.11): the wait for the previous launch's companion close, the start countdown, the
/// pre-launch companion apps, the set swaps, the parallel companion apps, the runs of min-ed-launcher with the restart
/// loop, the end-of-launch companion close and the auto-close countdown. One per window, called and awaited on its UI
/// thread; it reports through <see cref="ILaunchHost"/>.
/// </summary>
internal sealed partial class LaunchCoordinator
{
    private enum RunOutcome { Completed, Cancelled, LoginRequired, Failed }

    private readonly AppStore store;
    private readonly ILaunchHost host;
    private readonly bool startedBySteam;
    private readonly bool secondary;
    private readonly Func<TimeSpan, CancellationToken, Task> delay;
    private readonly CompanionTracker tracker;
    private readonly IReadOnlyList<OptionsSwapRunner> swapRunners;
    private readonly Func<bool> isEliteRunning;

    /// <summary>One per launch (countdown, runs, restarts, auto-close); Cancel and closing the window cancel it.</summary>
    private CancellationTokenSource? launchCts;

    /// <summary>A dry run's wait after min-ed-launcher exited, standing in for the game; <see cref="Cancel"/> ends it.</summary>
    private CancellationTokenSource? dryRunHold;

    /// <param name="tracker">The processes behind the companion apps the GUI started (shared with the Companion apps tab).</param>
    /// <param name="swapRunners">The Bindings and Graphics swaps (not used in a secondary window).</param>
    /// <param name="isEliteRunning">Whether the game runs (<see cref="OptionsSwap.IsEliteRunning"/>; tests pass their own). Called off the UI thread.</param>
    /// <param name="delay">The countdowns' and the companion close poll's wait (<see cref="Task.Delay(TimeSpan, CancellationToken)"/>; tests pass one that doesn't wait).</param>
    public LaunchCoordinator(AppStore store, ILaunchHost host, bool startedBySteam, bool secondary, CompanionTracker tracker,
        IReadOnlyList<OptionsSwapRunner> swapRunners, Func<bool> isEliteRunning, Func<TimeSpan, CancellationToken, Task>? delay = null)
    {
        this.store = store;
        this.host = host;
        this.startedBySteam = startedBySteam;
        this.secondary = secondary;
        this.tracker = tracker;
        this.swapRunners = swapRunners;
        this.isEliteRunning = isEliteRunning;
        this.delay = delay ?? Task.Delay;
    }

    public LaunchState State { get; private set; } = LaunchState.Idle;

    /// <summary>The launch button's text during a countdown ("CANCEL CLOSE (5s)") or a dry run's hold ("END DRY RUN"), or null.</summary>
    public string? ButtonCountdown { get; private set; }

    /// <summary>Set by the first launch; auto-launch at startup is skipped when the user got there first.</summary>
    public bool LaunchedSinceStart { get; private set; }

    /// <summary>Ends the launch in progress, if any; during a dry run's hold, only the hold (the game counts as closed).</summary>
    public void Cancel()
    {
        if (this.dryRunHold is CancellationTokenSource hold)
        {
            hold.Cancel();
        }
        else
        {
            this.launchCts?.Cancel();
        }
    }

    /// <summary>
    /// The window is closing (past its confirmation): companion apps are left running, so no close wait, and the launch's
    /// end doesn't start one; the launch in progress is cancelled.
    /// </summary>
    public void WindowClosing()
    {
        this.windowClosing = true;
        this.companionCloseCts?.Cancel();
        this.launchCts?.Cancel();
    }

    /// <summary>
    /// One launch: optional start countdown, then run; while the profile has auto-restart, count down its
    /// delay and run again; then auto-close if configured. Cancel at any point ends the whole launch.
    /// A login prompt, a missing CMDR or a start failure also end it (no restart, no auto-close).
    /// </summary>
    /// <param name="account">Who logs in (v0.10), fixed for the whole launch, restarts included.</param>
    public async Task RunAsync(int profileId, LaunchAccount? account, int startDelay)
    {
        using var cts = new CancellationTokenSource();
        this.launchCts = cts;
        this.LaunchedSinceStart = true;
        CancellationToken token = cts.Token;
        Task? companionClose = beginCompanionLaunch(profileId);

        // A header in the log file only, so launches are easy to find in it.
        this.host.WriteLogFile(Environment.NewLine + "==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
            + " Launch: " + (this.store.GetProfile(profileId)?.Name ?? "?") + " ====" + Environment.NewLine);
        logSetsNotSwitched(profileId);

        try
        {
            if (companionClose is { IsCompleted: false })
            {
                // A state that isn't Idle, so the button cancels this launch instead of starting another.
                setState(LaunchState.CountingDown);
                if (this.companionClosingApps)
                {
                    log("Waiting for the previous launch to finish closing its companion apps...");
                }

                await companionClose;
                if (token.IsCancellationRequested)
                {
                    log("Launch cancelled.");
                    return;
                }
            }

            if (startDelay > 0)
            {
                setState(LaunchState.CountingDown);
                string name = this.store.GetProfile(profileId)?.Name ?? "?";
                if (!await countdownAsync("Launching profile " + name + " in", "CANCEL LAUNCH", startDelay, token))
                {
                    log("Launch cancelled.");
                    return;
                }
            }

            while (true)
            {
                // Re-read every run, so edits made while running apply to the next restart.
                Profile? profile = this.store.GetProfile(profileId);
                if (profile == null)
                {
                    log("The profile no longer exists.");
                    return;
                }

                if (await runOnceAsync(profile, account, token) != RunOutcome.Completed)
                {
                    return;
                }

                if (!profile.AutoRestart)
                {
                    break;
                }

                setState(LaunchState.Restarting);
                if (!await countdownAsync("Restarting in", "CANCEL RESTART", profile.RestartDelay, token))
                {
                    log("Restart cancelled.");
                    return;
                }
            }

            // Before the auto-close countdown, and waited for when no game runs: a dry run's apps are closed before
            // the GUI closes (closing the GUI cancels a close still going). Closing, not Running, meanwhile: the
            // close prompt is only for a running min-ed-launcher. Cancel here still lets the close finish and only
            // calls off the auto-close.
            setState(LaunchState.Closing);
            await endCompanionLaunchAsync();

            AppConfig config = this.store.Config;
            if (config.AutoClose)
            {
                if (!await countdownAsync("Closing in", "CANCEL CLOSE", config.AutoRunDelay, token))
                {
                    log("Auto-close cancelled.");
                    return;
                }

                this.host.AutoClose();
            }
        }
        finally
        {
            _ = endCompanionLaunchAsync();
            this.launchCts = null;
            setState(LaunchState.Idle);
        }
    }

    private void log(string line) => this.host.Log(line);

    private void setState(LaunchState state)
    {
        this.State = state;
        this.host.StateChanged();
    }

    private void showButtonCountdown(string button, int seconds)
    {
        this.ButtonCountdown = button + " (" + seconds + "s)";
        this.host.StateChanged();
    }

    /// <summary>Once per launch in a secondary window, when the profile has a set that a main window would switch in.</summary>
    private void logSetsNotSwitched(int profileId)
    {
        Profile? profile = this.store.GetProfile(profileId);
        if (!this.secondary || profile == null)
        {
            return;
        }

        foreach (OptionsKind kind in new[] { OptionsKind.Bindings, OptionsKind.Graphics })
        {
            string set = profile.OptionsSet(kind);
            if (set.Length > 0)
            {
                string noun = kind.FolderName.ToLowerInvariant();
                log("Secondary window: " + noun + " set " + set + " isn't switched in, so the game uses its current " + noun
                    + ". Switching sets happens only in the main window.");
            }
        }
    }

    private async Task<RunOutcome> runOnceAsync(Profile profile, LaunchAccount? account, CancellationToken token)
    {
        AppConfig config = this.store.Config;

        List<string>? args = LaunchArgs.Build(config, profile, account, this.store.GetCmdr(account?.CmdrIndex), this.startedBySteam);
        if (args == null || account is not LaunchAccount launchAccount)
        {
            string why = LaunchArgs.WhyNot(account, this.secondary);
            log(why);
            this.host.Notice(why, "Launch");
            return RunOutcome.Failed;
        }

        setState(LaunchState.Running);

        // Companion apps (v0.6): pre-launch apps first, then the swap, then parallel apps, then min-ed-launcher.
        if (!await runPreLaunchCompanionsAsync(profile, token))
        {
            log("Cancelled.");
            return RunOutcome.Cancelled;
        }

        // Sets are linked in only for this run; any leftover swap is put back first. Never in a secondary window.
        List<OptionsSwapRunner> swapped = this.secondary
            ? []
            : await Task.Run(() => this.swapRunners.Where(runner => runner.SwapForRun(profile)).ToList());
        if (!this.secondary)
        {
            this.host.SetsSwapped();
        }

        try
        {
            if (token.IsCancellationRequested)
            {
                return RunOutcome.Cancelled;
            }

            await startParallelCompanionsAsync(profile);
            if (token.IsCancellationRequested)
            {
                return RunOutcome.Cancelled;
            }

            return await startAndWaitAsync(profile, launchAccount, args, token);
        }
        finally
        {
            foreach (OptionsSwapRunner runner in swapped)
            {
                _ = runner.StartRestore();
            }
        }
    }

    private async Task<RunOutcome> startAndWaitAsync(Profile profile, LaunchAccount account, List<string> args, CancellationToken token)
    {
        AppConfig config = this.store.Config;
        string startPath = Path.Combine(config.GameDir, MinEdLauncherInstaller.ExeNameIn(config));
        string login = LaunchArgs.UsesSteamLogin(account, this.startedBySteam) ? " (Steam login)" : " (Frontier login)";
        log("Starting (" + startPath + ") with: " + WindowsArgs.Join(args) + login);

        var launcher = new LauncherProcess(startPath, args, config.HideTokens);
        launcher.Output += this.host.Append;

        // Remember the last launched pair (v0.10: the profile and the account). Saved before the start, so a save
        // error can't leave a running min-ed-launcher behind; failing to save it doesn't stop the launch.
        try
        {
            this.store.RememberLaunch(profile.Id, account);
        }
        catch (IOException ex)
        {
            log(ex.Message);
        }

        int? exitCode;
        try
        {
            exitCode = await launcher.RunAsync(token);
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            log("Couldn't start min-ed-launcher: " + ex.Message);
            return RunOutcome.Failed;
        }

        log(exitCode is int code ? "min-ed-launcher exited: " + code
            : "min-ed-launcher couldn't be stopped and was left running (is it running as administrator?). Close it yourself before the next launch.");

        if (token.IsCancellationRequested)
        {
            log("Cancelled.");
            return RunOutcome.Cancelled;
        }

        if (launcher.WasLoginRequired)
        {
            Cmdr? cmdr = this.store.GetCmdr(account.CmdrIndex);
            string message = account.IsSteam
                ? "The Steam account was used, but min-ed-launcher asked for a Frontier login. "
                    + "Check that the Steam account owns Elite Dangerous and that Steam started this launcher."
                : "CMDR " + (cmdr?.Username ?? "?") + " (alias " + (cmdr?.Alias ?? "?") + ") isn't logged in. "
                + "Log in under Configuration → Profiles → Log in..., then launch again.";
            log(message);
            this.host.Notice(message, "Login required");
            return RunOutcome.LoginRequired;
        }

        if (exitCode != 0)
        {
            // min-ed-launcher failed (bad game folder, settings, network...). Restarting would
            // fail the same way, so stop here instead of looping.
            log("min-ed-launcher reported an error, so it won't be restarted. See the output above.");
            return RunOutcome.Failed;
        }

        if (config.DryRun)
        {
            // No game runs in a dry run, so min-ed-launcher exits as soon as its flow is done. The run stays up as if the
            // game ran, until the button ends it: that counts as the game closing, so restart and auto-close follow as
            // after a real game (v0.11, owner). Closing the window cancels the launch as before.
            log("Dry run: no game was started. The launch carries on as if it had been; END DRY RUN counts as closing the game.");
            using var hold = CancellationTokenSource.CreateLinkedTokenSource(token);
            this.dryRunHold = hold;
            this.ButtonCountdown = "END DRY RUN";
            this.host.StateChanged();
            try
            {
                await Task.Delay(Timeout.Infinite, hold.Token);
            }
            catch (OperationCanceledException)
            {
                // Ended by the button, or the launch was cancelled.
            }
            finally
            {
                this.dryRunHold = null;
                this.ButtonCountdown = null;
                this.host.StateChanged();
            }

            if (token.IsCancellationRequested)
            {
                log("Cancelled.");
                return RunOutcome.Cancelled;
            }

            log("Dry run ended: the game counts as closed.");
        }

        return RunOutcome.Completed;
    }

    /// <summary>
    /// Counts down in the console on one line, updating the number in place, and on the launch button
    /// (<paramref name="button"/> and the seconds left). False if cancelled. The log file gets one line at the end,
    /// with where the count stopped.
    /// </summary>
    private async Task<bool> countdownAsync(string label, string button, int seconds, CancellationToken token)
    {
        string shown = seconds + "s";
        this.host.Append(Environment.NewLine + label + " " + shown, "");
        showButtonCountdown(button, seconds);
        bool finished = false;
        try
        {
            for (int remaining = seconds; remaining > 0; remaining--)
            {
                await this.delay(TimeSpan.FromSeconds(1), token);
                // The whole line, so it reads right on a new one when something was written after it (v0.14).
                string next = (remaining - 1) + "s";
                this.host.ReplaceConsoleTail(label + " " + shown, label + " " + next);
                shown = next;
                showButtonCountdown(button, remaining - 1);
            }

            finished = true;
            return true;
        }
        catch (OperationCanceledException)
        {
            return false;
        }
        finally
        {
            this.ButtonCountdown = null;
            this.host.StateChanged();
            if (!this.host.WindowGone)
            {
                this.host.WriteLogFile(Environment.NewLine + label + " " + seconds + "s" + (finished ? "" : ", cancelled at " + shown));
            }

            this.host.Append(Environment.NewLine, Environment.NewLine);
        }
    }
}
