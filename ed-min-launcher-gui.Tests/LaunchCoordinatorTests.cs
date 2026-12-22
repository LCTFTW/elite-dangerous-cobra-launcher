using System.Text;

namespace ed_min_launcher_gui.Tests;

/// <summary>
/// <see cref="LaunchCoordinator"/> with a temp data folder, a temp copy of FakeLauncher as min-ed-launcher, countdowns
/// that don't wait and a host that records what the window would show (docs/plan.md "Tests").
/// </summary>
public sealed class LaunchCoordinatorTests : IDisposable
{
    private const int TimeoutMs = 30_000;

    private readonly FakeLauncherCopy fake = new();

    /// <summary>A second copy for the companion apps, so closing them never touches the min-ed-launcher stand-in.</summary>
    private readonly FakeLauncherCopy appFake = new();
    private readonly AppStore store;
    private readonly RecordingHost host = new();
    private readonly CompanionTracker tracker = new();
    private volatile bool eliteRunning;
    private int delays;

    /// <summary>Runs on each second of a countdown, before it "waits"; may cancel.</summary>
    private Action<int>? onDelay;

    public LaunchCoordinatorTests()
    {
        this.store = new AppStore(this.fake.Temp.Dir("data"));
        this.store.UpdateConfig(c => c with
        {
            GameDir = Path.GetDirectoryName(this.fake.ExePath)!,
            MinEdLauncherExecutable = Path.GetFileName(this.fake.ExePath),
        });
        Assert.True(this.store.TryAddCmdr("cmdr-user", "cmdr-alias"));
    }

    public void Dispose()
    {
        this.tracker.Stop();
        this.appFake.Dispose();
        this.fake.Dispose();
    }

    private LaunchAccount Cmdr => LaunchAccount.Cmdr(this.store.Cmdrs[0].Index);

    private LaunchCoordinator create(bool startedBySteam = false, bool secondary = false, IReadOnlyList<OptionsSwapRunner>? swapRunners = null)
    {
        LaunchCoordinator coordinator = new(this.store, this.host, startedBySteam, secondary, this.tracker, swapRunners ?? [],
            () => this.eliteRunning, async (_, token) =>
            {
                Interlocked.Increment(ref this.delays);
                this.onDelay?.Invoke(this.delays);
                token.ThrowIfCancellationRequested();
                await Task.Yield();   // the companion close polls with it: don't spin
            });
        this.host.Coordinator = coordinator;
        return coordinator;
    }

    /// <summary>A profile whose min-ed-launcher (the fake) follows <paramref name="script"/>.</summary>
    private Profile addProfile(string[] script, bool autoRestart = false, string bindingsSet = "")
    {
        string path = this.fake.Script(script);
        return this.store.AddProfile(new Profile
        {
            Name = "Test profile",
            AutoRestart = autoRestart,
            RestartDelay = 2,
            ExtraArgs = "--fake-script \"" + path + "\"",
            BindingsSet = bindingsSet,
        });
    }

    /// <summary>min-ed-launcher runs (a companion app's fake prints "ARGS: --fake-script").</summary>
    private int Runs => this.host.Output.Split("ARGS: /autorun").Length - 1;

    [Fact(Timeout = TimeoutMs)]
    public Task OneRun_GoesRunningClosingIdle_AndRemembersThePair() => UiThread.Run(async () =>
    {
        Profile profile = addProfile(["out hello from the fake"]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal([LaunchState.Running, LaunchState.Closing, LaunchState.Idle], this.host.States);
        Assert.True(coordinator.LaunchedSinceStart);
        Assert.Equal(1, Runs);
        Assert.Contains("ARGS: /autorun|/autoquit|waitForExit|/frontier|cmdr-alias|--fake-script|", this.host.Output);
        Assert.Contains("hello from the fake", this.host.Output);
        Assert.Contains(this.host.Logs, l => l.StartsWith("Starting (" + this.fake.ExePath + ") with: /autorun", StringComparison.Ordinal)
            && l.EndsWith(" (Frontier login)", StringComparison.Ordinal));
        Assert.Contains("min-ed-launcher exited: 0", this.host.Logs);
        Assert.Equal(profile.Id, this.store.Config.LastProfileId);
        Assert.Equal(this.store.Cmdrs[0].Index, this.store.Config.LastCmdrIndex);
        Assert.Empty(this.host.Notices);
        Assert.False(this.host.AutoClosed);
        Assert.Equal(0, this.fake.RunningCountAfterExit());
    });

    /// <summary>An empty executable setting means min-ed-launcher's own name, not the game folder itself (v0.13.2).</summary>
    [Fact(Timeout = TimeoutMs)]
    public Task EmptyExecutableSetting_UsesTheDefaultName() => UiThread.Run(async () =>
    {
        Profile profile = addProfile([]);
        string empty = this.fake.Temp.Dir("no launcher here");   // nothing to start: only the path matters
        this.store.UpdateConfig(c => c with { GameDir = empty, MinEdLauncherExecutable = "" });

        await create().RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains(this.host.Logs, l => l.StartsWith("Starting (" + Path.Combine(empty, MinEdLauncherInstaller.ExeName) + ")", StringComparison.Ordinal));
        Assert.Contains(this.host.Logs, l => l.StartsWith("Couldn't start min-ed-launcher: ", StringComparison.Ordinal));
        Assert.Equal(0, Runs);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task StartDelay_CountsDownOnTheButton_ThenRuns() => UiThread.Run(async () =>
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 3).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(3, this.delays);
        Assert.Equal(["CANCEL LAUNCH (3s)", "CANCEL LAUNCH (2s)", "CANCEL LAUNCH (1s)", "CANCEL LAUNCH (0s)"], this.host.ButtonTexts);
        Assert.Null(coordinator.ButtonCountdown);
        // The console only replaces a line that is exactly what was written before it: the first one, then each new one.
        Assert.Contains(Environment.NewLine + "Launching profile Test profile in 3s" + Environment.NewLine, this.host.Output);
        Assert.Contains(Environment.NewLine + "Launching profile Test profile in 3s", this.host.LogFile);
        string[] lines = [.. new[] { "3s", "2s", "1s", "0s" }.Select(s => "Launching profile Test profile in " + s)];
        Assert.Equal(lines.Zip(lines.Skip(1)), this.host.Replaced);
        Assert.Equal(1, Runs);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task CancelDuringTheStartDelay_StartsNothing() => UiThread.Run(async () =>
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();
        this.onDelay = n => coordinator.Cancel();

        await coordinator.RunAsync(profile.Id, Cmdr, 5).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, Runs);
        Assert.Contains("Launch cancelled.", this.host.Logs);
        Assert.Contains(Environment.NewLine + "Launching profile Test profile in 5s, cancelled at 5s", this.host.LogFile);
        Assert.Equal(LaunchState.Idle, coordinator.State);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task AutoRestart_RunsAgainAfterTheDelay_UntilCancelled() => UiThread.Run(async () =>
    {
        Profile profile = addProfile([], autoRestart: true);
        LaunchCoordinator coordinator = create();
        // Restart delay 2 s: the 3rd second is the second restart's countdown, cancelled there.
        this.onDelay = n =>
        {
            if (n == 3)
            {
                coordinator.Cancel();
            }
        };

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, Runs);
        Assert.Contains("Restart cancelled.", this.host.Logs);
        Assert.Contains(LaunchState.Restarting, this.host.States);
        Assert.DoesNotContain(LaunchState.Closing, this.host.States);
        Assert.Equal(LaunchState.Idle, coordinator.State);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task NonZeroExit_EndsTheLaunchWithoutARestart() => UiThread.Run(async () =>
    {
        Profile profile = addProfile(["exit 2"], autoRestart: true);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, Runs);
        Assert.Contains("min-ed-launcher exited: 2", this.host.Logs);
        Assert.Contains("min-ed-launcher reported an error, so it won't be restarted. See the output above.", this.host.Logs);
        Assert.Equal(0, this.delays);
    });

    /// <summary>Waits until min-ed-launcher (the fake) has exited <paramref name="count"/> times.</summary>
    private async Task waitForExits(int count)
    {
        while (this.host.Logs.Count(l => l == "min-ed-launcher exited: 0") < count)
        {
            await Task.Delay(20, TestContext.Current.CancellationToken);
        }

        await Task.Delay(200, TestContext.Current.CancellationToken);
    }

    [Fact(Timeout = TimeoutMs)]
    public Task DryRun_StaysRunningAfterTheExit_ThenEndingItCountsAsTheGameClosing() => UiThread.Run(async () =>
    {
        this.store.UpdateConfig(c => c with { DryRun = true, AutoClose = true, AutoRunDelay = 2 });
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        Task launch = coordinator.RunAsync(profile.Id, Cmdr, 0);
        await waitForExits(1);
        Assert.False(launch.IsCompleted);
        Assert.Equal(LaunchState.Running, coordinator.State);
        Assert.Equal("END DRY RUN", coordinator.ButtonCountdown);
        Assert.Equal(0, this.fake.RunningCountAfterExit());

        coordinator.Cancel();
        await launch.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, Runs);
        Assert.Contains("Dry run ended: the game counts as closed.", this.host.Logs);
        Assert.Equal(["END DRY RUN", "CANCEL CLOSE (2s)", "CANCEL CLOSE (1s)", "CANCEL CLOSE (0s)"], this.host.ButtonTexts);
        Assert.True(this.host.AutoClosed);
        Assert.Equal(LaunchState.Idle, coordinator.State);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task DryRun_WithAutoRestart_RestartsAfterEachEnd_UntilTheRestartIsCancelled() => UiThread.Run(async () =>
    {
        this.store.UpdateConfig(c => c with { DryRun = true });
        Profile profile = addProfile([], autoRestart: true);
        LaunchCoordinator coordinator = create();
        // Restart delay 2 s: the 3rd second is the second restart's countdown, cancelled there.
        this.onDelay = n =>
        {
            if (n == 3)
            {
                coordinator.Cancel();
            }
        };

        Task launch = coordinator.RunAsync(profile.Id, Cmdr, 0);
        await waitForExits(1);
        coordinator.Cancel();
        await waitForExits(2);
        coordinator.Cancel();
        await launch.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(2, Runs);
        Assert.Contains("Restart cancelled.", this.host.Logs);
        Assert.Equal(LaunchState.Idle, coordinator.State);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task DryRun_WindowClosingDuringTheHold_CancelsTheLaunch() => UiThread.Run(async () =>
    {
        this.store.UpdateConfig(c => c with { DryRun = true, AutoClose = true, AutoRunDelay = 2 });
        Profile profile = addProfile([], autoRestart: true);
        LaunchCoordinator coordinator = create();

        Task launch = coordinator.RunAsync(profile.Id, Cmdr, 0);
        await waitForExits(1);
        coordinator.WindowClosing();
        await launch.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, Runs);
        Assert.Contains("Cancelled.", this.host.Logs);
        Assert.Equal(0, this.delays);   // no restart and no auto-close countdown
        Assert.False(this.host.AutoClosed);
        Assert.Null(coordinator.ButtonCountdown);
        Assert.Equal(LaunchState.Idle, coordinator.State);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task LoginPrompt_EndsTheLaunch_WithTheLoginNotice() => UiThread.Run(async () =>
    {
        Profile profile = addProfile(["outn Username (Email): ", "readkey"], autoRestart: true);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        string message = "CMDR cmdr-user (alias cmdr-alias) isn't logged in. "
            + "Log in under Configuration → Profiles → Log in..., then launch again.";
        Assert.Equal([("Login required", message)], this.host.Notices);
        Assert.Contains(message, this.host.Logs);
        Assert.Equal(1, Runs);
        Assert.Equal(0, this.delays);
        Assert.Equal(0, this.fake.RunningCountAfterExit());
    });

    [Fact(Timeout = TimeoutMs)]
    public Task DeletedProfile_EndsTheLaunchAtTheNextRestart() => UiThread.Run(async () =>
    {
        Profile profile = addProfile([], autoRestart: true);
        LaunchCoordinator coordinator = create();
        this.onDelay = n => this.store.DeleteProfile(profile.Id);

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, Runs);
        Assert.Contains("The profile no longer exists.", this.host.Logs);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task AutoClose_AsksTheWindowToClose_AfterTheCountdown() => UiThread.Run(async () =>
    {
        this.store.UpdateConfig(c => c with { AutoClose = true, AutoRunDelay = 2 });
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.True(this.host.AutoClosed);
        Assert.Equal(2, this.delays);
        Assert.Equal(["CANCEL CLOSE (2s)", "CANCEL CLOSE (1s)", "CANCEL CLOSE (0s)"], this.host.ButtonTexts);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task CancelDuringAutoClose_KeepsTheWindowOpen() => UiThread.Run(async () =>
    {
        this.store.UpdateConfig(c => c with { AutoClose = true, AutoRunDelay = 2 });
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();
        this.onDelay = n => coordinator.Cancel();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.False(this.host.AutoClosed);
        Assert.Contains("Auto-close cancelled.", this.host.Logs);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task NoAccount_GivesTheSameNoticeAsV010_AndStartsNothing() => UiThread.Run(async () =>
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, null, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal([("Launch", "Choose a CMDR.")], this.host.Notices);
        Assert.Contains("Choose a CMDR.", this.host.Logs);
        Assert.Equal(0, Runs);
        Assert.Equal(LaunchState.Idle, coordinator.State);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task DeletedCmdr_GivesTheSameNoticeAsV010() => UiThread.Run(async () =>
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, LaunchAccount.Cmdr(this.store.Cmdrs[0].Index + 100), 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal([("Launch", "That CMDR no longer exists. Choose a CMDR.")], this.host.Notices);
        Assert.Equal(0, Runs);
    });

    [Theory(Timeout = TimeoutMs)]
    [InlineData(false)]
    [InlineData(true)]
    public Task SteamAccountWithoutASteamStart_GivesTheSameNoticeAsV010(bool secondary) => UiThread.Run(async () =>
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create(startedBySteam: false, secondary: secondary);

        await coordinator.RunAsync(profile.Id, LaunchAccount.Steam, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal([("Launch", LaunchArgs.WhyNot(LaunchAccount.Steam, secondary))], this.host.Notices);
        Assert.Equal(0, Runs);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task SteamAccountStartedBySteam_LaunchesWithSteam() => UiThread.Run(async () =>
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create(startedBySteam: true);

        await coordinator.RunAsync(profile.Id, LaunchAccount.Steam, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains("ARGS: /autorun|/autoquit|waitForExit|/steam|--fake-script|", this.host.Output);
        Assert.Contains(this.host.Logs, l => l.EndsWith(" (Steam login)", StringComparison.Ordinal));
        Assert.True(this.store.Config.LastSteamAccount);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task SecondaryWindow_SaysASetIsntSwitchedIn() => UiThread.Run(async () =>
    {
        Profile profile = addProfile([], bindingsSet: "Racing");
        LaunchCoordinator coordinator = create(secondary: true);

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains(this.host.Logs, l => l.StartsWith("Secondary window: bindings set Racing isn't used", StringComparison.Ordinal));
        Assert.Equal(1, Runs);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task MissingExe_LogsThatItCouldntStart() => UiThread.Run(async () =>
    {
        this.store.UpdateConfig(c => c with { MinEdLauncherExecutable = "missing.exe" });
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains(this.host.Logs, l => l.StartsWith("Couldn't start min-ed-launcher: ", StringComparison.Ordinal));
        Assert.Equal(LaunchState.Idle, coordinator.State);
    });

    private CompanionApp addApp(string name, string mode, string[] script)
    {
        string path = this.appFake.Script(script);
        return this.store.AddCompanion(new CompanionApp
        {
            Name = name,
            Path = this.appFake.ExePath,
            Args = "--fake-script \"" + path + "\"",
            Mode = mode,
        });
    }

    private Profile withApps(Profile profile, params CompanionApp[] apps)
    {
        Profile changed = profile with { CompanionApps = true, CompanionAppIds = [.. apps.Select(a => a.Id)] };
        this.store.UpdateProfile(changed);
        return changed;
    }

    /// <summary>A Bindings swap on temp folders, with a set "HOTAS", as OptionsSwapRunnerTests has it.</summary>
    private (OptionsSwap Swap, OptionsSwapRunner Runner) newSwap()
    {
        var swap = new OptionsSwap(OptionsKind.Bindings, this.fake.Temp.Dir("Options"), this.fake.Temp.Dir("ours"), () => this.eliteRunning);
        var runner = new OptionsSwapRunner(swap, this.host.Log, TimeSpan.FromMilliseconds(10));
        Directory.CreateDirectory(swap.GameFolder);
        File.WriteAllText(Path.Combine(swap.GameFolder, "Custom.4.2.binds"), "game's own");
        Directory.CreateDirectory(swap.SetFolder("HOTAS"));
        File.WriteAllText(Path.Combine(swap.SetFolder("HOTAS"), "Custom.4.2.binds"), "hotas");
        return (swap, runner);
    }

    [Fact(Timeout = TimeoutMs)]
    public Task PreLaunchApp_IsWaitedFor_AndItsExitCodeLogged() => UiThread.Run(async () =>
    {
        CompanionApp app = addApp("Pre", CompanionApp.PreLaunchMode, ["out pre says hi", "exit 4"]);
        Profile profile = withApps(addProfile([]), app);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains(this.host.Logs, l => l.StartsWith("Running Pre before the game with: --fake-script ", StringComparison.Ordinal));
        Assert.Contains("Pre exited: 4. The launch carries on.", this.host.Logs);
        string output = this.host.Output;
        int pre = output.IndexOf("[Pre] pre says hi", StringComparison.Ordinal);
        Assert.True(pre >= 0 && pre < output.IndexOf("ARGS: /autorun", StringComparison.Ordinal), output);
        Assert.Equal(1, Runs);
        Assert.False(coordinator.HasStartedCompanions);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task ParallelApp_IsStarted_AndClosedAfterTheRun_WhenNoEliteRuns() => UiThread.Run(async () =>
    {
        CompanionApp app = addApp("Par", CompanionApp.ParallelMode, ["wait"]);
        Profile profile = withApps(addProfile([]), app);
        LaunchCoordinator coordinator = create();
        Assert.Equal(1, coordinator.CompanionAppCount(profile));

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains(this.host.Logs, l => l.StartsWith("Starting Par with: --fake-script ", StringComparison.Ordinal));
        Assert.Contains("Closed Par.", this.host.Logs);
        Assert.Equal(0, this.appFake.RunningCountAfterExit());
        Assert.False(coordinator.HasStartedCompanions);
        Assert.Equal([true, false], this.host.LaunchActive);
    });

    [Fact(Timeout = TimeoutMs)]
    public Task ParallelApp_WhileEliteRuns_IsClosedOnlyOnceEliteHasClosed() => UiThread.Run(async () =>
    {
        CompanionApp app = addApp("Par", CompanionApp.ParallelMode, ["wait"]);
        Profile profile = withApps(addProfile([]), app);
        LaunchCoordinator coordinator = create();
        this.eliteRunning = true;

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, this.appFake.RunningCount());
        Assert.True(coordinator.StartedByLaunch(app.Path));
        Assert.True(coordinator.HasStartedCompanions);
        Task pending = coordinator.PendingCompanionClose!;
        Assert.False(pending.IsCompleted);

        this.eliteRunning = false;
        await pending.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains("Companion apps started by the launch close once Elite has closed.", this.host.Logs);
        Assert.Contains("Closed Par.", this.host.Logs);
        Assert.Equal(0, this.appFake.RunningCountAfterExit());
    });

    [Fact(Timeout = TimeoutMs)]
    public Task NextLaunch_TakesOverARunningApp_AndLeavesItAlone() => UiThread.Run(async () =>
    {
        CompanionApp app = addApp("Par", CompanionApp.ParallelMode, ["wait"]);
        Profile profile = withApps(addProfile([]), app);
        LaunchCoordinator coordinator = create();
        this.eliteRunning = true;
        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);
        Task firstClose = coordinator.PendingCompanionClose!;

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        await firstClose.WaitAsync(TestContext.Current.CancellationToken);   // called off by the second launch
        Assert.Contains("Par is already running, left alone.", this.host.Logs);
        Assert.Single(this.host.Logs, l => l.StartsWith("Starting Par", StringComparison.Ordinal));
        Assert.Equal(1, this.appFake.RunningCount());
        Assert.True(coordinator.StartedByLaunch(app.Path));

        this.eliteRunning = false;
        await coordinator.PendingCompanionClose!.WaitAsync(TestContext.Current.CancellationToken);
        Assert.Contains("Closed Par.", this.host.Logs);
        Assert.Equal(0, this.appFake.RunningCountAfterExit());
    });

    [Fact(Timeout = TimeoutMs)]
    public Task WindowClosing_LeavesTheAppsRunning() => UiThread.Run(async () =>
    {
        CompanionApp app = addApp("Par", CompanionApp.ParallelMode, ["wait"]);
        Profile profile = withApps(addProfile([]), app);
        LaunchCoordinator coordinator = create();
        this.eliteRunning = true;
        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        coordinator.WindowClosing();
        this.eliteRunning = false;
        await coordinator.PendingCompanionClose!.WaitAsync(TestContext.Current.CancellationToken);

        Assert.DoesNotContain("Closed Par.", this.host.Logs);
        Assert.Equal(1, this.appFake.RunningCount());
    });

    [Fact(Timeout = TimeoutMs)]
    public Task BindingsSet_IsSwappedInForTheRun_AndRestoredAfterIt() => UiThread.Run(async () =>
    {
        (OptionsSwap swap, OptionsSwapRunner runner) = newSwap();
        var restored = new TaskCompletionSource();
        runner.Restored += () => restored.TrySetResult();
        Profile profile = addProfile([], bindingsSet: "HOTAS");
        LaunchCoordinator coordinator = create(swapRunners: [runner]);
        OptionsState? duringRun = null;
        this.host.OnSetsSwapped = () => duringRun = swap.GetState();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);
        await restored.Task.WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(OptionsState.Swapped, duringRun);
        Assert.Equal(OptionsState.Normal, swap.GetState());
        Assert.Equal("game's own", File.ReadAllText(Path.Combine(swap.GameFolder, "Custom.4.2.binds")));
    });

    [Fact(Timeout = TimeoutMs)]
    public Task SecondaryWindow_SwapsNoSets_AndStartsNoCompanionApps() => UiThread.Run(async () =>
    {
        (OptionsSwap swap, OptionsSwapRunner runner) = newSwap();
        CompanionApp app = addApp("Par", CompanionApp.ParallelMode, ["wait"]);
        Profile profile = withApps(addProfile([], bindingsSet: "HOTAS"), app);
        LaunchCoordinator coordinator = create(secondary: true, swapRunners: [runner]);
        Assert.Equal(0, coordinator.CompanionAppCount(profile));

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, Runs);
        Assert.Equal(0, this.host.SetsSwappedCount);
        Assert.Equal(OptionsState.Normal, swap.GetState());
        Assert.DoesNotContain(this.host.Logs, l => l.StartsWith("Starting Par", StringComparison.Ordinal));
        Assert.Equal(0, this.appFake.RunningCount());
    });

    [Fact(Timeout = TimeoutMs)]
    public Task StartForLaunch_WithoutALaunch_SaysSo() => UiThread.Run(async () =>
    {
        CompanionApp app = addApp("Par", CompanionApp.ParallelMode, ["wait"]);
        LaunchCoordinator coordinator = create();

        await coordinator.StartForLaunchAsync(app).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal([("Start for this launch", "No launch is running.")], this.host.Notices);
        Assert.Equal(0, this.appFake.RunningCount());
    });

    /// <summary>
    /// Records what the window would show. The tests run on one thread like the window's (<see cref="UiThread"/>), except
    /// <see cref="Append"/>, which process output calls from background threads.
    /// </summary>
    private sealed class RecordingHost : ILaunchHost
    {
        private readonly object gate = new();
        private readonly StringBuilder output = new();
        private readonly StringBuilder logFile = new();

        public LaunchCoordinator? Coordinator { get; set; }
        private readonly List<string> logs = [];
        private readonly List<(string Title, string Message)> notices = [];

        /// <summary>A snapshot: an <see cref="OptionsSwapRunner"/> given <see cref="Log"/> can log from a pool thread.</summary>
        public List<string> Logs
        {
            get
            {
                lock (this.gate)
                {
                    return [.. this.logs];
                }
            }
        }

        public List<(string Title, string Message)> Notices
        {
            get
            {
                lock (this.gate)
                {
                    return [.. this.notices];
                }
            }
        }
        public List<LaunchState> States { get; } = [];
        public List<string> ButtonTexts { get; } = [];
        public List<(string Previous, string Text)> Replaced { get; } = [];
        public bool AutoClosed { get; private set; }

        public string Output
        {
            get
            {
                lock (this.gate)
                {
                    return this.output.ToString();
                }
            }
        }

        public string LogFile
        {
            get
            {
                lock (this.gate)
                {
                    return this.logFile.ToString();
                }
            }
        }

        public void Log(string line)
        {
            lock (this.gate)
            {
                this.logs.Add(line);
            }
        }

        public void Append(string text, string logText)
        {
            lock (this.gate)
            {
                this.output.Append(text);
                this.logFile.Append(logText);
            }
        }

        public void ReplaceConsoleTail(string previous, string text) => Replaced.Add((previous, text));

        public void WriteLogFile(string text)
        {
            lock (this.gate)
            {
                this.logFile.Append(text);
            }
        }

        public bool WindowGone => false;

        public void StateChanged()
        {
            LaunchCoordinator coordinator = Coordinator!;
            if (States.Count == 0 ? coordinator.State != LaunchState.Idle : States[^1] != coordinator.State)
            {
                States.Add(coordinator.State);
            }

            if (coordinator.ButtonCountdown is string text && (ButtonTexts.Count == 0 || ButtonTexts[^1] != text))
            {
                ButtonTexts.Add(text);
            }
        }

        public void Notice(string message, string title)
        {
            lock (this.gate)
            {
                this.notices.Add((title, message));
            }
        }

        public void AutoClose() => AutoClosed = true;

        public int SetsSwappedCount { get; private set; }

        public Action? OnSetsSwapped { get; set; }

        public void SetsSwapped()
        {
            SetsSwappedCount++;
            OnSetsSwapped?.Invoke();
        }

        public void CompanionsChanged()
        {
        }

        public List<bool> LaunchActive { get; } = [];

        public void LaunchActiveChanged(bool active) => LaunchActive.Add(active);
    }
}
