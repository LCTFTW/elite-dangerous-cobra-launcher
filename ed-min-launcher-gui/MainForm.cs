namespace ed_min_launcher_gui
{
    public partial class MainForm : Form
    {
        private readonly AppStore store;

        /// <summary>Whether Steam started the GUI (read once at startup). The CMDR list then shows the Steam account (v0.10).</summary>
        private readonly bool startedBySteam;

        // The launch panel's controls (v0.10, LaunchPanel), under the names the rest of the form has always used.
        private ListBox listBox_cmdrs => this.launchPanel.CmdrList;
        private ListBox listBox_profiles => this.launchPanel.ProfileList;
        private Label label_server_status => this.launchPanel.ServerStatus;
        private Button button_launch => this.launchPanel.LaunchButton;

        /// <summary>The console keeps at most this many characters; older text is trimmed from the top.</summary>
        private const int ConsoleMaxChars = 200_000;
        private const int ConsoleTrimToChars = 150_000;

        /// <summary>Runs the launches (v0.11): countdowns, companion apps, set swaps, runs, restarts and auto-close.</summary>
        private readonly LaunchCoordinator launch;

        /// <summary>The processes behind the companion apps the GUI started, shared by the launch and the Companion apps tab.</summary>
        private readonly CompanionTracker companionTracker = new();

        /// <summary>True while code rebinds the launch panel's profile list, so a selection change there isn't the user's (v0.10).</summary>
        private bool rebindingLaunchLists;

        /// <summary>True while config controls are being filled from the config, so their handlers don't write it back.</summary>
        private bool refreshingConfig;

        /// <summary>Set when auto-close closes the form, so closing doesn't ask for confirmation.</summary>
        private bool closingByAutoClose;

        /// <summary>Set once the form is really closing (past the confirmation).</summary>
        private bool formClosingConfirmed;

        /// <summary>min-ed-launcher releases, fetched once per app run (null = not fetched yet).</summary>
        private IReadOnlyList<MinEdRelease>? releases;

        /// <summary>The release list fetch, while one runs (or the last one).</summary>
        private Task? releasesLoading;

        /// <summary>The running install; closing the window cancels it.</summary>
        private CancellationTokenSource? installCts;

        /// <summary>From the Install click until it's done, the wait for the release list and the question included: no launch.</summary>
        private bool installing;

        /// <summary>The console's log file, written while the logToFile setting is on.</summary>
        private readonly ConsoleLog consoleLog = new(ConsoleLog.DefaultFolders());

        /// <summary>The Bindings and Graphics swaps: each links a profile's set in place of the game's folder around a run.</summary>
        private readonly OptionsSwapRunner bindingsSwap;
        private readonly OptionsSwapRunner graphicsSwap;

        private IEnumerable<OptionsSwapRunner> swapRunners => [this.bindingsSwap, this.graphicsSwap];

        /// <summary>The Bindings and Graphics tabs: the set lists.</summary>
        private readonly OptionSetsPage bindingsPage;
        private readonly OptionSetsPage graphicsPage;

        private IEnumerable<OptionSetsPage> optionPages => [this.bindingsPage, this.graphicsPage];

        /// <summary>The Companion apps tab (v0.6), between Console and Configuration.</summary>
        private readonly TabPage tabPage_companions;
        private readonly CompanionAppsPage companionsPage;

        /// <summary>The General tab's Steam launch option box (v0.8.1).</summary>
        private readonly SteamLaunchGroup steamLaunchGroup;
        private readonly UpdatesGroup updatesGroup;

        /// <summary>Show the first-start setup after the startup work (v0.8.1).</summary>
        private readonly bool showSetupAtStart;

        /// <summary>A line for the console at startup, such as the v0.8 settings copy (see <see cref="SettingsMigration"/>).</summary>
        private readonly string? startupNote;

        /// <param name="secondary">A secondary window (<c>--secondary</c>): give it a read-only store.</param>
        /// <param name="startupNote">Logged to the console when the window loads.</param>
        /// <param name="showSetup">Show the first-start setup once the startup work is done (v0.8.1); auto-run is skipped.</param>
        internal MainForm(AppStore store, bool startedBySteam, bool secondary = false, string? startupNote = null, bool showSetup = false)
        {
            // Set before InitializeComponent: designer-set values can fire the config handlers.
            this.store = store;
            this.startedBySteam = startedBySteam;
            this.secondary = secondary;
            this.startupNote = startupNote;
            this.showSetupAtStart = showSetup && !secondary;
            // Before InitializeComponent too: its handlers can read the launch state. The swaps only keep the log for later.
            this.bindingsSwap = newSwapRunner(OptionsKind.Bindings);
            this.graphicsSwap = newSwapRunner(OptionsKind.Graphics);
            this.launch = new LaunchCoordinator(store, this, startedBySteam, secondary, this.companionTracker,
                [this.bindingsSwap, this.graphicsSwap], OptionsSwap.IsEliteRunning);

            InitializeComponent();
            // The version is here and in the console's first line, not in the title bar (v0.8.2).
            this.label_version.Text = AppTitle.WithVersion(AppVersion.Current);
            this.bindingsPage = newOptionsPage(this.tabPage_config_bindings, this.bindingsSwap, "bindings", "HOTAS or Keyboard",
                "A set is a saved copy of the game's bindings. A profile that uses a set gets it for its launches; "
                + "changes you make in game are saved into the set. Load into game copies a set over the game's own bindings for good (after a backup).");
            this.graphicsPage = newOptionsPage(this.tabPage_config_graphics, this.graphicsSwap, "graphics settings", "VR or Flat",
                "A set is a saved copy of the game's graphics settings, including resolution, monitor and VR or flat. A profile that uses a set gets it "
                + "for its launches; changes you make in game are saved into the set. Load into game copies a set over the game's own settings for good (after a backup).");

            // Built here, before the zoom snapshot in OnLoad, at the console tab's size (docs/gotchas.md).
            this.tabPage_companions = new TabPage("Companion apps")
            {
                Name = "tabPage_companions",
                Padding = new Padding(3),
                Size = this.tabPage_console.Size,
                UseVisualStyleBackColor = true,
            };
            this.tabControl1.TabPages.Insert(1, this.tabPage_companions);
            this.steamLaunchGroup = new SteamLaunchGroup(this.tabPage_config_general,
                this.checkBox_conf_general_launcher_dryrun.Parent!, AppInstall.LaunchPath(), log);
            this.updatesGroup = new UpdatesGroup(this.tabPage_config_general, this.steamLaunchGroup.Group, this.store, log, trySaveSetting, updateBlockReason,
                closeForUpdate: Close, enabled: !this.secondary);
            this.companionsPage = new CompanionAppsPage(this.tabPage_companions, this.store, log, appendConsole,
                () => this.store.GetProfile(this.listBox_profiles.SelectedValue as int?), tracker: this.companionTracker);
            initCompanions();
            if (this.secondary)
            {
                enterSecondaryMode();
            }

            initLaunchPanel();
            initProfileMenu();
            initConsoleFollowing();

            this.Activated += MainForm_Activated;
            this.FormClosed += (_, _) => this.consoleLog.Close();

            if (Application.IsDarkModeEnabled)
            {
                // Visual-style tab pages paint a light background even in dark mode; use the themed control colour.
                foreach (TabPage page in new[] { this.tabPage_console, this.tabPage_companions, this.tabPage_config, this.tabPage_config_general,
                             this.tabPage_config_profiles, this.tabPage_config_bindings, this.tabPage_config_graphics })
                {
                    page.UseVisualStyleBackColor = false;
                }
            }
        }

        private OptionsSwapRunner newSwapRunner(OptionsKind kind) =>
            new(new OptionsSwap(kind, OptionsSwap.DefaultOptionsFolder(), AppFolders.Ours(), OptionsSwap.IsEliteRunning) { Warn = log }, log);

        private OptionSetsPage newOptionsPage(TabPage page, OptionsSwapRunner runner, string noun, string example, string info) =>
            new(page, runner, this.store, log, noun, example, info);

        private async void MainForm_Load(object sender, EventArgs e)
        {
            // First, so the version is at the top of every log file a bug report comes with.
            log(AppTitle.WithVersion(AppVersion.Current));
            refreshUiData();
            if (this.startupNote != null)
            {
                log(this.startupNote);
            }
            // v0.9: a missing or broken known-apps.json only means no apps are found; say so once.
            if (KnownApps.Real.Problem is string knownAppsProblem)
            {
                log(knownAppsProblem);
            }
            if (this.startedBySteam)
            {
                log("Started by Steam: the Steam account is at the top of the CMDR list.");
            }

            if (this.secondary)
            {
                // No swap recovery, game folder detection or auto-run: those are the main window's.
                log("Secondary window: it only launches. Settings, profiles, sets and companion apps are changed in the main window, "
                    + "and changes made there show here after a restart of this window.");
                await showServerStatusAsync();
                return;
            }

            foreach (OptionsSwapRunner runner in this.swapRunners)
            {
                await runner.RecoverAtStartupAsync();
                if (windowClosing)
                {
                    return;
                }
            }

            foreach (OptionSetsPage page in this.optionPages)
            {
                page.RefreshList();
            }

            await detectGameDirAsync();
            if (windowClosing)
            {
                return;
            }

            // v0.9: at most once a day, in the background (after the game folder, for min-ed-launcher's version). Not
            // awaited: auto-run doesn't wait for it, and it never updates by itself.
            _ = this.updatesGroup.CheckAtStartAsync();

            if (this.showSetupAtStart)
            {
                // The server status loads behind the setup. No auto-run after it: the user is setting up.
                Task<bool> status = showServerStatusAsync();
                await Task.Yield();   // after the window has shown, so the setup opens over it
                while (this.installing && !windowClosing)
                {
                    await Task.Delay(250);   // the setup has its own Install: not two at once
                }

                runSetup();
                await status;
                return;
            }

            if (!await showServerStatusAsync())
            {
                return;
            }

            AppConfig launcherConfig = this.store.Config;
            if (launcherConfig.AutoRun)
            {
                // refreshLists already selected the last launched pair if both still exist.
                Profile? lastProfile = this.store.GetProfile(launcherConfig.LastProfileId);
                if (lastProfile == null)
                {
                    log("Auto-launch skipped: no last launched profile.");
                    return;
                }

                // v0.10: only the remembered account, and only if it's listed (never another account instead).
                LaunchAccount? remembered = this.store.RememberedAccount(this.startedBySteam);
                if (LaunchTexts.AutoRunAccount(remembered, listedAccountKeys()) is not LaunchAccount account)
                {
                    log(remembered is { IsSteam: true }
                        ? "Auto-launch skipped: the last launch used the Steam account, which needs a start from Steam."
                        : "Auto-launch skipped: the last CMDR isn't available.");
                    return;
                }

                // The user may have started a launch by hand while the startup checks ran.
                if (this.launch.State != LaunchState.Idle || this.launch.LaunchedSinceStart)
                {
                    return;
                }

                if (this.installing)
                {
                    log("Auto-launch skipped: min-ed-launcher is being installed.");
                    return;
                }

                // Or picked another pair meanwhile: launching the remembered one would launch what isn't shown.
                if (selectedAccount() != account || (this.listBox_profiles.SelectedValue as int?) != lastProfile.Id)
                {
                    log("Auto-launch skipped: another CMDR or profile is selected.");
                    return;
                }

                await this.launch.RunAsync(lastProfile.Id, account, LaunchDelay.AutoLaunch(launcherConfig.AutoRunDelay));
            }
        }

        /// <summary>Fetches and shows the server status. False if the window closed meanwhile.</summary>
        /// <remarks>
        /// After the first fetch, a timer fetches again every 5 minutes (v0.8), skipping a tick while a fetch still runs.
        /// It's a WinForms timer: ticks run on the UI thread and stop with the window.
        /// </remarks>
        private async Task<bool> showServerStatusAsync()
        {
            this.fetchingServerStatus = true;
            string server_status;
            try
            {
                server_status = "SERVER STATUS: " + await FrontierApi.GetServerStatusAsync();
            }
            finally
            {
                this.fetchingServerStatus = false;
            }

            if (windowClosing)
            {
                return false;
            }

            this.label_server_status.Text = server_status;
            if (this.serverStatusTimer == null)
            {
                this.serverStatusTimer = new System.Windows.Forms.Timer { Interval = (int)ServerStatusInterval.TotalMilliseconds };
                this.serverStatusTimer.Tick += async (_, _) =>
                {
                    if (!this.fetchingServerStatus && !windowClosing)
                    {
                        await showServerStatusAsync();
                    }
                };
                this.FormClosed += (_, _) => this.serverStatusTimer.Dispose();
                this.serverStatusTimer.Start();
            }

            return true;
        }

        private static readonly TimeSpan ServerStatusInterval = TimeSpan.FromMinutes(5);
        private System.Windows.Forms.Timer? serverStatusTimer;
        private bool fetchingServerStatus;

        /// <summary>True once the window is closing (past the confirmation) or closed: work after an <c>await</c> stops then.</summary>
        private bool windowClosing => this.formClosingConfirmed || this.IsDisposed || this.Disposing;

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            // Shows in Visual Studio's Output window (and DebugView): who closed the window, if a close ever surprises us.
            System.Diagnostics.Trace.WriteLine("MainForm closing, reason " + e.CloseReason + ":" + Environment.NewLine + Environment.StackTrace);

            if (this.launch.State == LaunchState.Running && !this.closingByAutoClose && e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult answer = MessageBox.Show(
                    "min-ed-launcher is still running. Closing stops it (a game that has already started keeps running)."
                    + (this.launch.HasStartedCompanions ? " Companion apps started by the launch keep running." : "") + " Close anyway?",
                    "Close " + AppTitle.Name, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);

                if (answer != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }

            // A textbox edit is only saved on Leave, which closing the window doesn't always fire. A secondary window saves nothing.
            try
            {
                if (!this.secondary)
                {
                    saveTextConfig();
                    saveWindowPlacement();
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log("Could not save the settings on close: " + ex.Message);
            }

            // Closing leaves companion apps running: no close wait, and the launch's end doesn't start one.
            this.formClosingConfirmed = true;
            this.launch.WindowClosing();
            this.installCts?.Cancel();
            this.companionsPage.StopManualRuns();

            if (this.secondary)
            {
                return;   // the swaps are the main window's
            }

            // This can wait for a restore that is copying a set right now (see RecoverOnClose): show that the window is busy.
            Cursor.Current = Cursors.WaitCursor;
            foreach (OptionsSwapRunner runner in this.swapRunners)
            {
                runner.RecoverOnClose();
            }
        }

        private void refreshUiData()
        {
            // A secondary window has no Configuration or Companion apps tab (their controls stay out of the window).
            if (!this.secondary)
            {
                refreshConfigControls();
            }

            refreshLists();
            if (!this.secondary)
            {
                this.companionsPage.RefreshList();
            }
        }

        /// <summary><see cref="Ui.TrySave"/> on this window, with the error in the console too.</summary>
        private bool trySave(string title, Action change, Action? revert = null) => Ui.TrySave(this, title, change, revert, log);

        /// <summary><see cref="trySave"/> for a General tab setting: on failure the controls show the stored settings again.</summary>
        private bool trySaveSetting(Action change) => trySave("Save settings", change, refreshConfigControls);
    }
}
