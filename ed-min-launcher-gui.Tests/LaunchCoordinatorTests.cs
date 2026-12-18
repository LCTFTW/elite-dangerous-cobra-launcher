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
    private readonly AppStore store;
    private readonly RecordingHost host = new();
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

    public void Dispose() => this.fake.Dispose();

    private LaunchAccount Cmdr => LaunchAccount.Cmdr(this.store.Cmdrs[0].Index);

    private LaunchCoordinator create(bool startedBySteam = false, bool secondary = false)
    {
        LaunchCoordinator? coordinator = null;
        coordinator = new LaunchCoordinator(this.store, this.host, startedBySteam, secondary, (_, token) =>
        {
            this.delays++;
            this.onDelay?.Invoke(this.delays);
            token.ThrowIfCancellationRequested();
            return Task.CompletedTask;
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

    private int Runs => this.host.Output.Split("ARGS: ").Length - 1;

    [Fact(Timeout = TimeoutMs)]
    public async Task OneRun_GoesRunningClosingIdle_AndRemembersThePair()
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
        Assert.Equal(0, this.fake.RunningCount());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task StartDelay_CountsDownOnTheButton_ThenRuns()
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 3).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(3, this.delays);
        Assert.Equal(["CANCEL LAUNCH (3s)", "CANCEL LAUNCH (2s)", "CANCEL LAUNCH (1s)", "CANCEL LAUNCH (0s)"], this.host.ButtonTexts);
        Assert.Null(coordinator.ButtonCountdown);
        Assert.Contains(Environment.NewLine + "Launching profile Test profile in 3s", this.host.Output);
        Assert.Contains(Environment.NewLine + "Launching profile Test profile in 3s", this.host.LogFile);
        Assert.Equal(["2s", "1s", "0s"], this.host.Replaced);
        Assert.Equal(1, Runs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancelDuringTheStartDelay_StartsNothing()
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();
        this.onDelay = n => coordinator.Cancel();

        await coordinator.RunAsync(profile.Id, Cmdr, 5).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(0, Runs);
        Assert.Contains("Launch cancelled.", this.host.Logs);
        Assert.Contains(Environment.NewLine + "Launching profile Test profile in 5s, cancelled at 5s", this.host.LogFile);
        Assert.Equal(LaunchState.Idle, coordinator.State);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AutoRestart_RunsAgainAfterTheDelay_UntilCancelled()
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
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NonZeroExit_EndsTheLaunchWithoutARestart()
    {
        Profile profile = addProfile(["exit 2"], autoRestart: true);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, Runs);
        Assert.Contains("min-ed-launcher exited: 2", this.host.Logs);
        Assert.Contains("min-ed-launcher reported an error, so it won't be restarted. See the output above.", this.host.Logs);
        Assert.Equal(0, this.delays);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task LoginPrompt_EndsTheLaunch_WithTheLoginNotice()
    {
        Profile profile = addProfile(["outn Username (Email): ", "readkey"], autoRestart: true);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        string message = "CMDR cmdr-user (alias cmdr-alias) isn't logged in. "
            + "Log in under Configuration → CMDRs → Log in..., then launch again.";
        Assert.Equal([("Login required", message)], this.host.Notices);
        Assert.Contains(message, this.host.Logs);
        Assert.Equal(1, Runs);
        Assert.Equal(0, this.delays);
        Assert.Equal(0, this.fake.RunningCount());
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DeletedProfile_EndsTheLaunchAtTheNextRestart()
    {
        Profile profile = addProfile([], autoRestart: true);
        LaunchCoordinator coordinator = create();
        this.onDelay = n => this.store.DeleteProfile(profile.Id);

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal(1, Runs);
        Assert.Contains("The profile no longer exists.", this.host.Logs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task AutoClose_AsksTheWindowToClose_AfterTheCountdown()
    {
        this.store.UpdateConfig(c => c with { AutoClose = true, AutoRunDelay = 2 });
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.True(this.host.AutoClosed);
        Assert.Equal(2, this.delays);
        Assert.Equal(["CANCEL CLOSE (2s)", "CANCEL CLOSE (1s)", "CANCEL CLOSE (0s)"], this.host.ButtonTexts);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task CancelDuringAutoClose_KeepsTheWindowOpen()
    {
        this.store.UpdateConfig(c => c with { AutoClose = true, AutoRunDelay = 2 });
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();
        this.onDelay = n => coordinator.Cancel();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.False(this.host.AutoClosed);
        Assert.Contains("Auto-close cancelled.", this.host.Logs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task NoAccount_GivesTheSameNoticeAsV010_AndStartsNothing()
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, null, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal([("Launch", "Choose a CMDR.")], this.host.Notices);
        Assert.Contains("Choose a CMDR.", this.host.Logs);
        Assert.Equal(0, Runs);
        Assert.Equal(LaunchState.Idle, coordinator.State);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task DeletedCmdr_GivesTheSameNoticeAsV010()
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, LaunchAccount.Cmdr(this.store.Cmdrs[0].Index + 100), 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal([("Launch", "That CMDR no longer exists. Choose a CMDR.")], this.host.Notices);
        Assert.Equal(0, Runs);
    }

    [Theory(Timeout = TimeoutMs)]
    [InlineData(false)]
    [InlineData(true)]
    public async Task SteamAccountWithoutASteamStart_GivesTheSameNoticeAsV010(bool secondary)
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create(startedBySteam: false, secondary: secondary);

        await coordinator.RunAsync(profile.Id, LaunchAccount.Steam, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Equal([("Launch", LaunchArgs.WhyNot(LaunchAccount.Steam, secondary))], this.host.Notices);
        Assert.Equal(0, Runs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SteamAccountStartedBySteam_LaunchesWithSteam()
    {
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create(startedBySteam: true);

        await coordinator.RunAsync(profile.Id, LaunchAccount.Steam, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains("ARGS: /autorun|/autoquit|waitForExit|/steam|--fake-script|", this.host.Output);
        Assert.Contains(this.host.Logs, l => l.EndsWith(" (Steam login)", StringComparison.Ordinal));
        Assert.True(this.store.Config.LastSteamAccount);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task SecondaryWindow_SaysASetIsntSwitchedIn()
    {
        Profile profile = addProfile([], bindingsSet: "Racing");
        LaunchCoordinator coordinator = create(secondary: true);

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains(this.host.Logs, l => l.StartsWith("Secondary window: bindings set Racing isn't switched in", StringComparison.Ordinal));
        Assert.Equal(1, Runs);
    }

    [Fact(Timeout = TimeoutMs)]
    public async Task MissingExe_LogsThatItCouldntStart()
    {
        this.store.UpdateConfig(c => c with { MinEdLauncherExecutable = "missing.exe" });
        Profile profile = addProfile([]);
        LaunchCoordinator coordinator = create();

        await coordinator.RunAsync(profile.Id, Cmdr, 0).WaitAsync(TestContext.Current.CancellationToken);

        Assert.Contains(this.host.Logs, l => l.StartsWith("Couldn't start min-ed-launcher: ", StringComparison.Ordinal));
        Assert.Equal(LaunchState.Idle, coordinator.State);
    }

    /// <summary>Records what the window would show. <see cref="Append"/> comes from background threads.</summary>
    private sealed class RecordingHost : ILaunchHost
    {
        private readonly object gate = new();
        private readonly StringBuilder output = new();
        private readonly StringBuilder logFile = new();

        public LaunchCoordinator? Coordinator { get; set; }
        public List<string> Logs { get; } = [];
        public List<(string Title, string Message)> Notices { get; } = [];
        public List<LaunchState> States { get; } = [];
        public List<string> ButtonTexts { get; } = [];
        public List<string> Replaced { get; } = [];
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
                Logs.Add(line);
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

        public string ReplaceConsoleTail(string previous, string text)
        {
            Replaced.Add(text);
            return text;
        }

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

        public void Notice(string message, string title) => Notices.Add((title, message));

        public void AutoClose() => AutoClosed = true;

        public Task? BeginCompanionLaunch(int profileId) => null;

        public bool CompanionClosingApps => false;

        public Task<bool> RunPreLaunchCompanionsAsync(Profile profile, CancellationToken token) => Task.FromResult(!token.IsCancellationRequested);

        public Task<IReadOnlyList<OptionsSwapRunner>> SwapForRunAsync(Profile profile) => Task.FromResult<IReadOnlyList<OptionsSwapRunner>>([]);

        public Task StartParallelCompanionsAsync(Profile profile) => Task.CompletedTask;

        public Task EndCompanionLaunchAsync() => Task.CompletedTask;
    }
}
