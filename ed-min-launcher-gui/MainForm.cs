using System.Diagnostics;

namespace ed_min_launcher_gui
{
    public partial class MainForm : Form
    {
        private readonly AppStore store;

        /// <summary>Whether Steam started the GUI (read once at startup). Steam-compatible profiles then use <c>/steam</c>.</summary>
        private readonly bool startedBySteam;

        private enum LaunchState { Idle, CountingDown, Running, Restarting, Closing }

        private enum RunOutcome { Completed, Cancelled, LoginRequired, Failed }

        /// <summary>The console keeps at most this many characters; older text is trimmed from the top.</summary>
        private const int ConsoleMaxChars = 200_000;
        private const int ConsoleTrimToChars = 150_000;

        private LaunchState launchState = LaunchState.Idle;

        /// <summary>One per launch (countdown, runs, restarts, auto-close); Cancel and closing the form cancel it.</summary>
        private CancellationTokenSource? launchCts;

        /// <summary>Set when auto-close closes the form, so closing doesn't ask for confirmation.</summary>
        private bool closingByAutoClose;

        /// <summary>min-ed-launcher releases, fetched once per app run (null = not fetched yet).</summary>
        private IReadOnlyList<MinEdRelease>? releases;
        private bool releasesLoading;

        /// <summary>The console's log file, written while the logToFile setting is on.</summary>
        private readonly ConsoleLog consoleLog = new(ConsoleLog.DefaultFolders());

        /// <summary>The Bindings and Graphics tabs: each links a profile's set in place of the game's folder around a run (see "Keybinds design" in docs/plan.md).</summary>
        private readonly OptionSetsPage bindingsPage;
        private readonly OptionSetsPage graphicsPage;

        private IEnumerable<OptionSetsPage> optionPages => [this.bindingsPage, this.graphicsPage];

        internal MainForm(AppStore store, bool startedBySteam)
        {
            // Set before InitializeComponent: designer-set values can fire the config handlers.
            this.store = store;
            this.startedBySteam = startedBySteam;

            InitializeComponent();
            this.bindingsPage = newOptionsPage(this.tabPage_config_bindings, OptionsKind.Bindings, "bindings", "HOTAS or Keyboard",
                "A set is a saved copy of the game's bindings. A profile that uses a set gets it for its launches; "
                + "changes you make in game are saved into the set. Load into game copies a set over the game's own bindings for good (after a backup).");
            this.graphicsPage = newOptionsPage(this.tabPage_config_graphics, OptionsKind.Graphics, "graphics settings", "VR or Flat",
                "A set is a saved copy of the game's graphics settings, including resolution, monitor and VR or flat. A profile that uses a set gets it "
                + "for its launches; changes you make in game are saved into the set. Load into game copies a set over the game's own settings for good (after a backup).");
            this.Activated += MainForm_Activated;
            this.FormClosed += (_, _) => this.consoleLog.Close();

            if (Application.IsDarkModeEnabled)
            {
                // Visual-style tab pages paint a light background even in dark mode; use the themed control colour.
                foreach (TabPage page in new[] { this.tabPage_console, this.tabPage_config, this.tabPage_config_general,
                             this.tabPage_config_profiles, this.tabPage_config_cmdrs, this.tabPage_config_bindings, this.tabPage_config_graphics })
                {
                    page.UseVisualStyleBackColor = false;
                }
            }
        }

        private OptionSetsPage newOptionsPage(TabPage page, OptionsKind kind, string noun, string example, string info) =>
            new(page, new OptionsSwap(kind, OptionsSwap.DefaultOptionsFolder(), OptionsSwap.DefaultOurFolder(), OptionsSwap.IsEliteRunning),
                this.store, log, noun, example, info);

        private async void Form1_Load(object sender, EventArgs e)
        {
            refreshUiData();
            if (this.startedBySteam)
            {
                log("Started by Steam: profiles marked for Steam login will use it.");
            }

            foreach (OptionSetsPage page in this.optionPages)
            {
                await page.RecoverAtStartupAsync();
            }

            await detectGameDirAsync();
            AppConfig launcherConfig = this.store.Config;

            string server_status = "SERVER STATUS: " + await FrontierApi.GetServerStatusAsync();

            this.label_server_status.Text = server_status;

            if (launcherConfig.AutoRun)
            {
                // refreshLists already selected the last launched profile if it still exists.
                Profile? lastProfile = this.store.GetProfile(launcherConfig.LastProfileId);
                if (lastProfile == null)
                {
                    log("Auto-launch skipped: no last launched profile.");
                    return;
                }

                await runLaunchAsync(lastProfile.Id, launcherConfig.AutoRunDelay);
            }
        }

        /// <summary>
        /// Fills in an empty game folder from the Steam/Epic/Frontier install, off the UI thread
        /// (it reads the registry and every Steam library).
        /// </summary>
        private async Task detectGameDirAsync()
        {
            if (this.store.Config.GameDir.Length > 0)
            {
                return;
            }

            (string Dir, bool HasLauncher)? found = await Task.Run(() =>
                GameDirDetector.Detect() is string dir
                    ? (dir, File.Exists(Path.Combine(dir, GameDirDetector.LauncherExe)))
                    : ((string, bool)?)null);

            // The user may have typed a folder while detection ran.
            if (found is not { } f || this.IsDisposed || this.store.Config.GameDir.Length > 0)
            {
                return;
            }

            this.store.UpdateConfig(c => c with
            {
                GameDir = f.Dir,
                MinEdLauncherExecutable = f.HasLauncher ? GameDirDetector.LauncherExe : c.MinEdLauncherExecutable,
            });
            refreshConfigControls();
            log("Game folder detected: " + f.Dir);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (this.launchState == LaunchState.Running && !this.closingByAutoClose && e.CloseReason == CloseReason.UserClosing)
            {
                DialogResult answer = MessageBox.Show(
                    "min-ed-launcher is still running. Closing stops it (a game that has already started keeps running). Close anyway?",
                    "Close ed-min-launcher-gui", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);

                if (answer != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
            }

            // A textbox edit is only saved on Leave, which closing the window doesn't always fire.
            saveTextConfig();
            this.launchCts?.Cancel();

            foreach (OptionSetsPage page in this.optionPages)
            {
                page.RecoverOnClose();
            }
        }

        private void refreshUiData()
        {
            refreshConfigControls();
            refreshLists();
        }

        private void refreshConfigControls()
        {
            AppConfig launcherConfig = this.store.Config;

            this.checkBox_conf_general_launcher_dryrun.Checked = launcherConfig.DryRun;
            this.checkBox_conf_general_gui_hide_tokens.Checked = launcherConfig.HideTokens;
            this.checkBox_conf_general_gui_log_to_file.Checked = launcherConfig.LogToFile;
            this.textBox_conf_general_launcher_exe.Text = launcherConfig.MinEdLauncherExecutable;
            this.textBox_conf_general_game_dir.Text = launcherConfig.GameDir;
            this.checkBox_conf_general_gui_autolaunch.Checked = launcherConfig.AutoRun;
            this.checkBox_conf_general_gui_autoclose.Checked = launcherConfig.AutoClose;
            this.numericUpDown_conf_general_gui_launch_delay.Value = launcherConfig.AutoRunDelay;
            this.comboBox_conf_general_gui_color_mode.SelectedIndex = ColorModes.All.ToList().IndexOf(ColorModes.Normalize(launcherConfig.ColorMode));
            updateInstalledLabel();
        }

        /// <summary>Rebinds the three lists from the store, keeping each selection by id where possible.</summary>
        private void refreshLists()
        {
            List<KeyValuePair<int?, string>> profiles = getProfiles();

            // The launch list falls back to the last launched profile.
            bindList(this.listBox_profiles, profiles, (this.listBox_profiles.SelectedValue as int?) ?? this.store.Config.LastProfileId);
            bindList(this.listBox_config_profiles, profiles, this.listBox_config_profiles.SelectedValue as int?);
            refreshCmdrList();
            foreach (OptionSetsPage page in this.optionPages)
            {
                page.RefreshList();
            }
        }

        /// <summary>
        /// Binds a typed list (so an empty list also clears the box). Selects <paramref name="selectKey"/> if it's
        /// still there, else the neighbour of the old selection (after a delete), else the first item.
        /// </summary>
        private static void bindList(ListBox list, List<KeyValuePair<int?, string>> items, int? selectKey)
        {
            int oldIndex = list.SelectedIndex;

            list.DataSource = null;
            list.DisplayMember = "Value";
            list.ValueMember = "Key";
            list.DataSource = items;

            int index = selectKey == null ? -1 : items.FindIndex(kv => kv.Key == selectKey);
            if (index < 0 && items.Count > 0)
            {
                index = oldIndex >= 0 ? Math.Min(oldIndex, items.Count - 1) : 0;
            }

            list.SelectedIndex = Math.Min(index, list.Items.Count - 1);
        }

        /// <summary>
        /// Rebinds the Config tab's CMDR list with each alias's login status, if any text changed.
        /// Also runs when the window is activated, so a login done in another window shows up.
        /// </summary>
        private void refreshCmdrList()
        {
            // Logins are min-ed-launcher's, so always look in its real folder, even with a dev data folder.
            string minEdLauncherFolder = AppStore.DefaultFolder();
            List<KeyValuePair<int?, string>> cmdrs = this.store.Cmdrs
                .Select(c => new KeyValuePair<int?, string>(
                    c.Index, LoginStatus.Label(cmdrText(c), LoginStatus.HasStoredLogin(minEdLauncherFolder, c.Alias))))
                .ToList();

            if (this.listBox_config_cmdr.DataSource is List<KeyValuePair<int?, string>> current && current.SequenceEqual(cmdrs))
            {
                return;
            }

            bindList(this.listBox_config_cmdr, cmdrs, this.listBox_config_cmdr.SelectedValue as int?);
        }

        private void MainForm_Activated(object? sender, EventArgs e) => refreshCmdrList();

        private List<KeyValuePair<int?, string>> getCommanders() =>
            this.store.Cmdrs.Select(c => new KeyValuePair<int?, string>(c.Index, cmdrText(c))).ToList();

        private static string cmdrText(Cmdr c) => "CMDR " + c.Username + " [" + c.Alias + "]";

        private List<KeyValuePair<int?, string>> getProfiles() =>
            this.store.Profiles.Select(p => new KeyValuePair<int?, string>(p.Id, p.Name)).ToList();

        private async void button_launch_Click(object sender, EventArgs e)
        {
            if (this.launchState != LaunchState.Idle)
            {
                this.launchCts?.Cancel();
                return;
            }

            Profile? selectedProfile = this.store.GetProfile(this.listBox_profiles.SelectedValue as int?);
            if (selectedProfile == null)
            {
                showInfo("Select a profile first.", "Launch");
                return;
            }

            await runLaunchAsync(selectedProfile.Id, 0);
        }

        private static void showInfo(string message, string title)
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private void setState(LaunchState state)
        {
            this.launchState = state;
            if (!this.IsDisposed)
            {
                this.button_launch.Text = state == LaunchState.Idle ? "LAUNCH" : "CANCEL";
            }
        }

        /// <summary>
        /// One launch: optional start countdown, then run; while the profile has auto-restart, count down its
        /// delay and run again; then auto-close if configured. Cancel at any point ends the whole launch.
        /// A login prompt, a missing CMDR or a start failure also end it (no restart, no auto-close).
        /// </summary>
        private async Task runLaunchAsync(int profileId, int startDelay)
        {
            using var cts = new CancellationTokenSource();
            this.launchCts = cts;
            CancellationToken token = cts.Token;

            // A header in the log file only, so launches are easy to find in it.
            writeLogFile(Environment.NewLine + "==== " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                + " Launch: " + (this.store.GetProfile(profileId)?.Name ?? "?") + " ====" + Environment.NewLine);

            try
            {
                if (startDelay > 0)
                {
                    setState(LaunchState.CountingDown);
                    string name = this.store.GetProfile(profileId)?.Name ?? "?";
                    if (!await countdownAsync("Launching profile " + name + " in", startDelay, token))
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

                    if (await runOnceAsync(profile, token) != RunOutcome.Completed)
                    {
                        return;
                    }

                    if (!profile.AutoRestart)
                    {
                        break;
                    }

                    setState(LaunchState.Restarting);
                    if (!await countdownAsync("Restarting in", profile.RestartDelay, token))
                    {
                        log("Restart cancelled.");
                        return;
                    }
                }

                AppConfig config = this.store.Config;
                if (config.AutoClose)
                {
                    setState(LaunchState.Closing);
                    if (!await countdownAsync("Closing in", config.AutoRunDelay, token))
                    {
                        log("Auto-close cancelled.");
                        return;
                    }

                    this.closingByAutoClose = true;
                    this.Close();
                }
            }
            finally
            {
                this.launchCts = null;
                setState(LaunchState.Idle);
            }
        }

        private async Task<RunOutcome> runOnceAsync(Profile profile, CancellationToken token)
        {
            AppConfig config = this.store.Config;

            List<string>? args = LaunchArgs.Build(config, profile, this.store.GetCmdr(profile.CmdrIndex), this.startedBySteam);
            if (args == null)
            {
                showInfo("Profile '" + profile.Name + "' has no CMDR. Edit the profile and choose one.", "Launch");
                return RunOutcome.Failed;
            }

            setState(LaunchState.Running);

            // Sets are linked in only for this run; any leftover swap is put back first.
            List<OptionSetsPage> swapped = await Task.Run(() => this.optionPages.Where(page => page.SwapForRun(profile)).ToList());
            foreach (OptionSetsPage page in this.optionPages)
            {
                page.RefreshList();
            }

            try
            {
                return await startAndWaitAsync(profile, args, token);
            }
            finally
            {
                foreach (OptionSetsPage page in swapped)
                {
                    page.StartRestore();
                }
            }
        }

        private async Task<RunOutcome> startAndWaitAsync(Profile profile, List<string> args, CancellationToken token)
        {
            AppConfig config = this.store.Config;
            string startPath = Path.Combine(config.GameDir, config.MinEdLauncherExecutable);
            string login = LaunchArgs.UsesSteamLogin(profile, this.startedBySteam) ? " (Steam login)" : " (Frontier login)";
            log("Starting (" + startPath + ") with: " + string.Join(" ", args) + login);

            var launcher = new LauncherProcess(startPath, args, config.HideTokens);
            launcher.Output += appendConsole;

            // Remember the last launched profile. Saved before the start, so a save error can't leave
            // a running min-ed-launcher behind; failing to save it doesn't stop the launch.
            try
            {
                this.store.UpdateConfig(c => c with { LastProfileId = profile.Id });
            }
            catch (IOException ex)
            {
                log(ex.Message);
            }

            int exitCode;
            try
            {
                exitCode = await launcher.RunAsync(token);
            }
            catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
            {
                log("Couldn't start min-ed-launcher: " + ex.Message);
                return RunOutcome.Failed;
            }

            log("min-ed-launcher exited: " + exitCode);

            if (token.IsCancellationRequested)
            {
                log("Cancelled.");
                return RunOutcome.Cancelled;
            }

            if (launcher.WasLoginRequired)
            {
                string alias = this.store.GetCmdr(profile.CmdrIndex)?.Alias ?? "?";
                string message = "Profile '" + profile.Name + "' (alias " + alias + ") isn't logged in. "
                    + "Run min-ed-launcher once manually with /frontier " + alias + " to log in, then launch again.";
                log(message);
                showInfo(message, "Login required");
                return RunOutcome.LoginRequired;
            }

            if (exitCode != 0)
            {
                // min-ed-launcher failed (bad game folder, settings, network...). Restarting would
                // fail the same way, so stop here instead of looping.
                log("min-ed-launcher reported an error, so it won't be restarted. See the output above.");
                return RunOutcome.Failed;
            }

            return RunOutcome.Completed;
        }

        /// <summary>Counts down in the console on one line, updating the number in place. False if cancelled.</summary>
        private async Task<bool> countdownAsync(string label, int seconds, CancellationToken token)
        {
            string shown = seconds + "s";
            appendConsole(Environment.NewLine + label + " " + shown);
            try
            {
                for (int remaining = seconds; remaining > 0; remaining--)
                {
                    await Task.Delay(1000, token);
                    shown = replaceConsoleTail(shown, (remaining - 1) + "s");
                }

                appendConsole(Environment.NewLine);
                return true;
            }
            catch (OperationCanceledException)
            {
                appendConsole(Environment.NewLine);
                return false;
            }
        }

        /// <summary>Appends launcher output. Called from background threads.</summary>
        private void appendConsole(string text)
        {
            if (this.IsDisposed || this.Disposing)
            {
                return;
            }

            if (this.InvokeRequired)
            {
                try
                {
                    this.BeginInvoke(new Action<string>(appendConsole), text);
                }
                catch (InvalidOperationException)
                {
                    // The form is closing.
                }

                return;
            }

            RichTextBox console = this.richTextBox_console;
            console.AppendText(text);
            writeLogFile(text);

            if (console.TextLength > ConsoleMaxChars)
            {
                // Trim from the top, at a line start, keeping the newest ConsoleTrimToChars characters.
                string all = console.Text;
                int cut = all.Length - ConsoleTrimToChars;
                int lineStart = all.IndexOf('\n', cut);
                console.Text = all.Substring(lineStart >= 0 ? lineStart + 1 : cut);
            }

            console.SelectionStart = console.TextLength;
            console.ScrollToCaret();
        }

        /// <summary>
        /// Replaces <paramref name="previous"/> at the end of the console with <paramref name="text"/> (UI thread only).
        /// If something else was appended since, appends <paramref name="text"/> instead. Returns <paramref name="text"/>.
        /// </summary>
        private string replaceConsoleTail(string previous, string text)
        {
            if (this.IsDisposed || this.Disposing)
            {
                return text;
            }

            RichTextBox console = this.richTextBox_console;
            int start = console.TextLength - previous.Length;
            if (start >= 0)
            {
                console.Select(start, previous.Length);
                if (console.SelectedText == previous)
                {
                    console.SelectedText = text;
                    console.SelectionStart = console.TextLength;
                    console.ScrollToCaret();
                    return text;
                }
            }

            appendConsole(" " + text);
            return text;
        }

        /// <summary>
        /// Appends <paramref name="text"/> to the log file when the setting is on (UI thread only). The log's own
        /// notices (fallback folder, stopped) go to the console, and so into the log too if it still works.
        /// </summary>
        private void writeLogFile(string text)
        {
            if (!this.store.Config.LogToFile)
            {
                return;
            }

            string? notice = this.consoleLog.Write(text);
            if (notice != null)
            {
                log(notice);
            }
        }

        /// <summary>A line from the GUI itself in the console.</summary>
        private void log(string line)
        {
            appendConsole(Environment.NewLine + line + Environment.NewLine);
        }

        private void button_config_cmdr_delete_Click(object sender, EventArgs e)
        {
            int? index = this.listBox_config_cmdr.SelectedValue as int?;
            if (index == null)
            {
                showInfo("Select a CMDR first.", "Delete CMDR");
                return;
            }

            if (!this.store.TryDeleteCmdr(index.Value, out IReadOnlyList<string> usedBy))
            {
                if (usedBy.Count > 0)
                {
                    MessageBox.Show("CMDR is used by profiles: " + string.Join(", ", usedBy) + ". Remove or edit those profiles first.",
                        "Can't delete CMDR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                return;
            }

            refreshLists();
        }
        private void button_config_cmdr_add_Click(object sender, EventArgs e)
        {
            var AddCmdrForm = new AddCmdr(this.store);
            AddCmdrForm.ShowDialog();
            refreshLists();
        }

        private void button_config_profiles_add_Click(object sender, EventArgs e)
        {
            Form profileForm = new EditProfile(this.store, getCommanders(), this.bindingsPage.ListSets(), this.graphicsPage.ListSets());

            profileForm.ShowDialog();

            refreshLists();

        }
        private void button_config_profiles_edit_Click(object sender, EventArgs e)
        {
            Profile? profile = this.store.GetProfile(this.listBox_config_profiles.SelectedValue as int?);
            if (profile == null)
            {
                showInfo("Select a profile first.", "Edit profile");
                return;
            }

            Form profileForm = new EditProfile(this.store, getCommanders(), this.bindingsPage.ListSets(), this.graphicsPage.ListSets(), profile);

            profileForm.ShowDialog();

            refreshLists();
        }

        private void button_config_profiles_up_Click(object? sender, EventArgs e) => moveSelectedProfile(down: false);

        private void button_config_profiles_down_Click(object? sender, EventArgs e) => moveSelectedProfile(down: true);

        /// <summary>Moves the selected profile one place; the selection follows it (owner, 2026-12-08).</summary>
        private void moveSelectedProfile(bool down)
        {
            if (this.listBox_config_profiles.SelectedValue is not int id)
            {
                showInfo("Select a profile first.", down ? "Move profile down" : "Move profile up");
                return;
            }

            if (this.store.MoveProfile(id, down))
            {
                refreshLists();
            }
        }

        private void button_config_profiles_delete_Click(object sender, EventArgs e)
        {
            int? id = this.listBox_config_profiles.SelectedValue as int?;
            if (id == null)
            {
                showInfo("Select a profile first.", "Delete profile");
                return;
            }

            this.store.DeleteProfile(id.Value);
            refreshLists();
        }

        /// <summary>One entry in the version dropdown; <see cref="Release"/> is null when nothing can be installed.</summary>
        private sealed record VersionChoice(string Text, MinEdRelease? Release)
        {
            public override string ToString() => Text;
        }

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // The release list is fetched once per app run, the first time the Configuration tab is opened.
            if (this.tabControl1.SelectedTab == this.tabPage_config && this.releases == null && !this.releasesLoading)
            {
                _ = loadReleasesAsync();
            }
        }

        private async void button_refresh_versions_Click(object sender, EventArgs e)
        {
            await loadReleasesAsync();
        }

        private async Task loadReleasesAsync()
        {
            if (this.releasesLoading)
            {
                return;
            }

            this.releasesLoading = true;
            this.button_refresh_versions.Enabled = false;
            this.comboBox_minlauncher_version.Items.Clear();
            this.comboBox_minlauncher_version.Items.Add(new VersionChoice("Loading...", null));
            this.comboBox_minlauncher_version.SelectedIndex = 0;

            bool offline = false;
            try
            {
                this.releases = await MinEdLauncherInstaller.GetReleasesAsync(CancellationToken.None);
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException or InvalidOperationException)
            {
                this.releases = Array.Empty<MinEdRelease>();
                offline = true;
                log("Couldn't load the min-ed-launcher release list: " + ex.Message);
            }
            finally
            {
                this.releasesLoading = false;
                if (!this.IsDisposed)
                {
                    this.button_refresh_versions.Enabled = true;
                }
            }

            if (!this.IsDisposed)
            {
                fillVersionList(offline);
            }
        }

        private void fillVersionList(bool offline)
        {
            IReadOnlyList<MinEdRelease> list = this.releases ?? Array.Empty<MinEdRelease>();
            MinEdRelease? defaultRelease = MinEdLauncherInstaller.DefaultRelease(list);

            string defaultText = MinEdLauncherInstaller.CompatibleVersion == null ? "Latest" : "Latest compatible";
            defaultText += defaultRelease != null ? " (" + defaultRelease.Tag + ")" : offline ? " (offline)" : " (none found)";

            ComboBox box = this.comboBox_minlauncher_version;
            box.BeginUpdate();
            box.Items.Clear();
            box.Items.Add(new VersionChoice(defaultText, defaultRelease));
            foreach (MinEdRelease release in list)
            {
                box.Items.Add(new VersionChoice(release.Tag + (MinEdLauncherInstaller.IsCompatible(release) ? "" : " (untested)"), release));
            }

            box.SelectedIndex = 0;
            box.EndUpdate();
        }

        private void updateInstalledLabel()
        {
            AppConfig config = this.store.Config;
            string exe = config.MinEdLauncherExecutable.Length > 0 ? config.MinEdLauncherExecutable : MinEdLauncherInstaller.ExeName;
            string? version = config.GameDir.Length > 0 ? MinEdLauncherInstaller.InstalledVersion(Path.Combine(config.GameDir, exe)) : null;
            this.label_minlauncher_installed.Text = "Installed: " + (version ?? "none");
        }

        private async void button_download_minlauncher_Click(object sender, EventArgs e)
        {
            const string title = "Install min-ed-launcher";

            if (this.launchState != LaunchState.Idle)
            {
                showInfo("Stop the current launch first.", title);
                return;
            }

            saveTextConfig();
            string gameDir = this.store.Config.GameDir;
            if (gameDir.Length == 0 || !Directory.Exists(gameDir))
            {
                showInfo("Set the Elite Dangerous folder first.", title);
                return;
            }

            if (this.releases == null)
            {
                await loadReleasesAsync();
            }

            MinEdRelease? release = (this.comboBox_minlauncher_version.SelectedItem as VersionChoice)?.Release;
            if (release == null)
            {
                showInfo("No min-ed-launcher release is available. Check your connection and press Refresh.", title);
                return;
            }

            string? installed = MinEdLauncherInstaller.InstalledVersion(Path.Combine(gameDir, MinEdLauncherInstaller.ExeName));
            if (installed != null)
            {
                DialogResult answer = MessageBox.Show(
                    MinEdLauncherInstaller.ExeName + " " + installed + " is already installed. Replace it with " + release.Tag + "?",
                    title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            this.button_download_minlauncher.Enabled = false;
            this.button_launch.Enabled = false;
            this.tabControl1.SelectedTab = this.tabPage_console;

            try
            {
                // Progress<T> reports on the UI thread (captured here).
                await MinEdLauncherInstaller.InstallAsync(release, gameDir, new Progress<string>(log), CancellationToken.None);
                this.store.UpdateConfig(c => c with { MinEdLauncherExecutable = MinEdLauncherInstaller.ExeName });
                refreshConfigControls();
                showInfo("Installed min-ed-launcher " + release.Tag + ".", title);
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or TaskCanceledException or TimeoutException)
            {
                log("Install failed: " + ex.Message);
                MessageBox.Show("Installing min-ed-launcher failed: " + ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                if (!this.IsDisposed)
                {
                    this.button_download_minlauncher.Enabled = true;
                    this.button_launch.Enabled = true;
                }
            }
        }

        private void button_open_config_Click(object sender, EventArgs e)
        {
            Process.Start("explorer.exe", this.store.FolderPath);
        }

        private void button_open_gamedir_Click(object sender, EventArgs e)
        {
            Process.Start("explorer.exe", this.store.Config.GameDir);
        }

        private void checkBox_conf_general_gui_hide_tokens_CheckedChanged(object? sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { HideTokens = this.checkBox_conf_general_gui_hide_tokens.Checked });
        }

        private void checkBox_conf_general_gui_log_to_file_CheckedChanged(object? sender, EventArgs e)
        {
            bool on = this.checkBox_conf_general_gui_log_to_file.Checked;
            this.store.UpdateConfig(c => c with { LogToFile = on });
            if (!on)
            {
                this.consoleLog.Close();
            }
        }

        private void button_conf_general_gui_open_logs_Click(object? sender, EventArgs e)
        {
            string? folder = this.consoleLog.FolderToShow();
            if (folder == null)
            {
                showInfo("No log folder could be created next to the exe or in your local app data.", "Open log folder");
                return;
            }

            var psi = new ProcessStartInfo("explorer.exe");
            psi.ArgumentList.Add(folder);
            Process.Start(psi);
        }

        private void checkBox_conf_general_launcher_dryrun_CheckedChanged(object sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { DryRun = checkBox_conf_general_launcher_dryrun.Checked });
        }

        private void textBox_conf_general_launcher_exe_Leave(object sender, EventArgs e)
        {
            saveTextConfig();
        }

        private void checkBox_conf_general_gui_autolaunch_CheckedChanged(object sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { AutoRun = checkBox_conf_general_gui_autolaunch.Checked });
        }

        private void checkBox_conf_general_gui_autoclose_CheckedChanged(object sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { AutoClose = checkBox_conf_general_gui_autoclose.Checked });
        }

        private void numericUpDown_conf_general_gui_launch_delay_ValueChanged(object sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { AutoRunDelay = (int)numericUpDown_conf_general_gui_launch_delay.Value });
        }

        private void comboBox_conf_general_gui_color_mode_SelectedIndexChanged(object? sender, EventArgs e)
        {
            int index = this.comboBox_conf_general_gui_color_mode.SelectedIndex;
            if (index < 0 || index >= ColorModes.All.Count)
            {
                return;
            }

            // Also reached when refreshConfigControls shows the stored value: only a real change is saved.
            string mode = ColorModes.All[index];
            if (mode == ColorModes.Normalize(this.store.Config.ColorMode))
            {
                return;
            }

            try
            {
                this.store.UpdateConfig(c => c with { ColorMode = mode });
            }
            catch (IOException ex)
            {
                log(ex.Message);
                return;
            }

            log("Colour mode changes apply the next time you start the GUI.");
        }

        private void textBox_conf_general_game_dir_Leave(object sender, EventArgs e)
        {
            saveTextConfig();
        }

        /// <summary>Saves both config textboxes (on Leave, after Browse and on close; the store skips unchanged values).</summary>
        private void saveTextConfig()
        {
            string exe = this.textBox_conf_general_launcher_exe.Text.Trim();
            string gameDir = this.textBox_conf_general_game_dir.Text.Trim();
            this.store.UpdateConfig(c => c with { MinEdLauncherExecutable = exe, GameDir = gameDir });
            updateInstalledLabel();
        }

        private void button_browse_gamedir_Click(object sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog
            {
                Description = "Select the Elite Dangerous folder (the one with EDLaunch.exe)",
                UseDescriptionForTitle = true,
                ShowNewFolderButton = false,
            };

            string current = this.textBox_conf_general_game_dir.Text.Trim();
            if (current.Length > 0 && Directory.Exists(current))
            {
                dialog.InitialDirectory = current;
            }

            if (dialog.ShowDialog(this) != DialogResult.OK)
            {
                return;
            }

            this.textBox_conf_general_game_dir.Text = dialog.SelectedPath;

            // Fill in the launcher name if it's empty and the exe is there.
            if (this.textBox_conf_general_launcher_exe.Text.Trim().Length == 0
                && File.Exists(Path.Combine(dialog.SelectedPath, GameDirDetector.LauncherExe)))
            {
                this.textBox_conf_general_launcher_exe.Text = GameDirDetector.LauncherExe;
            }

            saveTextConfig();
        }
    }
}
