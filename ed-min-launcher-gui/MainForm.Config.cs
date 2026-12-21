using System.Diagnostics;

namespace ed_min_launcher_gui
{
    /// <summary>The General tab: settings, game folder detection and the min-ed-launcher version and install. Part of <see cref="MainForm"/>.</summary>
    public partial class MainForm
    {
        /// <summary>
        /// Fills in an empty game folder from the Steam/Frontier install, off the UI thread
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

            try
            {
                this.store.UpdateConfig(c => c with
                {
                    GameDir = f.Dir,
                    MinEdLauncherExecutable = f.HasLauncher ? GameDirDetector.LauncherExe : c.MinEdLauncherExecutable,
                });
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // At startup, so no dialog: the folder is detected again next time.
                log("Game folder detected (" + f.Dir + "), but it couldn't be saved: " + ex.Message);
                return;
            }

            refreshConfigControls();
            refreshOptionPanes();
            log("Game folder detected: " + f.Dir);
        }

        /// <summary>The sets pages' first tab, which reads the game folder for built-in presets (v0.13).</summary>
        private void refreshOptionPanes()
        {
            foreach (OptionSetsPage page in this.optionPages)
            {
                page.RefreshFirstTab();
            }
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
            this.refreshingConfig = true;
            this.numericUpDown_conf_general_gui_launch_delay.Value = Math.Clamp(
                launcherConfig.AutoRunDelay, (int)this.numericUpDown_conf_general_gui_launch_delay.Minimum, (int)this.numericUpDown_conf_general_gui_launch_delay.Maximum);
            this.refreshingConfig = false;
            this.comboBox_conf_general_gui_color_mode.SelectedIndex = ColorModes.All.ToList().IndexOf(ColorModes.Normalize(launcherConfig.ColorMode));
            updateInstalledLabel();
            this.steamLaunchGroup.Update(launcherConfig.GameDir);
            this.updatesGroup.Refresh();
            showLaunchButtonText();
        }

        /// <summary>Why an update can't be applied now (v0.9), or null: never during a launch, a min-ed-launcher install or while the game runs.</summary>
        private string? updateBlockReason() =>
            this.launch.State != LaunchState.Idle ? "Stop the current launch first, then update."
            : this.installing ? "Wait until min-ed-launcher is installed, then update."
            : OptionsSwap.IsEliteRunning() ? "Close Elite Dangerous first, then update."
            : null;

        /// <summary>One entry in the version dropdown; <see cref="Release"/> is null when nothing can be installed.</summary>
        private sealed record VersionChoice(string Text, MinEdRelease? Release)
        {
            public override string ToString() => Text;
        }

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // The release list is fetched once per app run, the first time the Configuration tab is opened.
            if (this.tabControl1.SelectedTab == this.tabPage_config && this.releases == null)
            {
                _ = loadReleasesAsync();
            }

            if (this.tabControl1.SelectedTab == this.tabPage_companions)
            {
                _ = this.companionsPage.RefreshStatusAsync();
            }

            // Text appended while another tab was shown may not have scrolled the hidden console.
            if (this.tabControl1.SelectedTab == this.tabPage_console)
            {
                showConsole();
            }
        }

        private async void button_refresh_versions_Click(object sender, EventArgs e)
        {
            await loadReleasesAsync();
        }

        /// <summary>
        /// Fetches the release list and fills the dropdown. While a fetch is in flight, returns that one, so Install can
        /// wait for it instead of finding "Loading...".
        /// </summary>
        private Task loadReleasesAsync()
        {
            if (this.releasesLoading is { IsCompleted: false } loading)
            {
                return loading;
            }

            this.releasesLoading = fetchReleasesAsync();
            return this.releasesLoading;
        }

        private async Task fetchReleasesAsync()
        {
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
            string exe = MinEdLauncherInstaller.ExeNameIn(config);
            string? version = config.GameDir.Length > 0 ? MinEdLauncherInstaller.InstalledVersion(Path.Combine(config.GameDir, exe)) : null;
            this.label_minlauncher_installed.Text = "Installed: " + (version ?? "none");
        }

        private async void button_download_minlauncher_Click(object sender, EventArgs e)
        {
            const string title = "Install min-ed-launcher";

            if (this.launch.State != LaunchState.Idle)
            {
                Ui.Info(this, "Stop the current launch first.", title);
                return;
            }

            if (!trySave(title, saveTextConfig))
            {
                return;
            }

            string gameDir = this.store.Config.GameDir;
            if (gameDir.Length == 0 || !Directory.Exists(gameDir))
            {
                Ui.Info(this, "Set the Elite Dangerous folder first.", title);
                return;
            }

            // From here on, before the first wait: a second click or a launch (auto-launch too) would otherwise run into the
            // install, while the list loads or the question is open (v0.13.2).
            this.installing = true;
            this.button_download_minlauncher.Enabled = false;
            this.button_launch.Enabled = false;
            try
            {
                await installSelectedAsync(gameDir, title);
            }
            finally
            {
                this.installing = false;
                if (!windowClosing)
                {
                    this.button_download_minlauncher.Enabled = true;
                    this.button_launch.Enabled = true;
                }
            }
        }

        /// <summary>The install behind the button: waits for the release list, asks before replacing, downloads and installs.</summary>
        private async Task installSelectedAsync(string gameDir, string title)
        {
            // Wait for a list that is still loading (first open, or Refresh), so the dropdown isn't "Loading...".
            if (this.releases == null || this.releasesLoading is { IsCompleted: false })
            {
                await loadReleasesAsync();
                if (windowClosing)
                {
                    return;
                }
            }

            MinEdRelease? release = (this.comboBox_minlauncher_version.SelectedItem as VersionChoice)?.Release;
            if (release == null)
            {
                Ui.Info(this, "No min-ed-launcher release is available. Check your connection and press Refresh.", title);
                return;
            }

            string? installed = MinEdLauncherInstaller.InstalledVersion(Path.Combine(gameDir, MinEdLauncherInstaller.ExeName));
            if (installed != null)
            {
                DialogResult answer = MessageBox.Show(this,
                    MinEdLauncherInstaller.ExeName + " " + installed + " is already installed. Replace it with " + release.Tag + "?",
                    title, MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
            }

            this.tabControl1.SelectedTab = this.tabPage_console;

            using var cts = new CancellationTokenSource();
            this.installCts = cts;
            try
            {
                // Progress<T> reports on the UI thread (captured here).
                await MinEdLauncherInstaller.InstallAsync(release, gameDir, new Progress<string>(log), cts.Token);
                if (windowClosing)
                {
                    return;
                }

                trySaveSetting(() => this.store.UpdateConfig(c => c with { MinEdLauncherExecutable = MinEdLauncherInstaller.ExeName }));
                refreshConfigControls();
                Ui.Info(this, "Installed min-ed-launcher " + release.Tag + ".", title);
            }
            catch (OperationCanceledException) when (cts.IsCancellationRequested)
            {
                // The window is closing; the installer has cleaned up its temp folder.
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException or InvalidDataException or UnauthorizedAccessException or TaskCanceledException or TimeoutException)
            {
                if (!windowClosing)
                {
                    log("Install failed: " + ex.Message);
                    MessageBox.Show(this, "Installing min-ed-launcher failed: " + ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            finally
            {
                this.installCts = null;
            }
        }

        private void button_open_config_Click(object sender, EventArgs e)
        {
            Ui.OpenInExplorer(this, this.store.FolderPath);
        }

        private void button_open_gamedir_Click(object sender, EventArgs e)
        {
            // An empty path would open Explorer at its default folder instead.
            string gameDir = this.store.Config.GameDir;
            if (gameDir.Length == 0 || !Directory.Exists(gameDir))
            {
                Ui.Info(this, gameDir.Length == 0
                    ? "Set the Elite Dangerous folder first."
                    : "The Elite Dangerous folder doesn't exist: " + gameDir, "Open game folder");
                return;
            }

            Ui.OpenInExplorer(this, gameDir);
        }

        private void checkBox_conf_general_gui_hide_tokens_CheckedChanged(object? sender, EventArgs e)
        {
            trySaveSetting(() => this.store.UpdateConfig(c => c with { HideTokens = this.checkBox_conf_general_gui_hide_tokens.Checked }));
        }

        private void checkBox_conf_general_gui_log_to_file_CheckedChanged(object? sender, EventArgs e)
        {
            bool on = this.checkBox_conf_general_gui_log_to_file.Checked;
            if (trySaveSetting(() => this.store.UpdateConfig(c => c with { LogToFile = on })) && !on)
            {
                this.consoleLog.Close();
            }
        }

        private void button_conf_general_gui_open_logs_Click(object? sender, EventArgs e)
        {
            string? folder = this.consoleLog.FolderToShow();
            if (folder == null)
            {
                Ui.Info(this, "No log folder could be created next to the exe or in your local app data.", "Open log folder");
                return;
            }

            Ui.OpenInExplorer(this, folder);
        }

        private void checkBox_conf_general_launcher_dryrun_CheckedChanged(object sender, EventArgs e)
        {
            trySaveSetting(() => this.store.UpdateConfig(c => c with { DryRun = checkBox_conf_general_launcher_dryrun.Checked }));
            showLaunchButtonText();
        }

        private void textBox_conf_general_launcher_exe_Leave(object sender, EventArgs e)
        {
            // No revert for text: the user keeps what they typed and can try again.
            trySave("Save settings", saveTextConfig);
        }

        private void checkBox_conf_general_gui_autolaunch_CheckedChanged(object sender, EventArgs e)
        {
            trySaveSetting(() => this.store.UpdateConfig(c => c with { AutoRun = checkBox_conf_general_gui_autolaunch.Checked }));
        }

        private void checkBox_conf_general_gui_autoclose_CheckedChanged(object sender, EventArgs e)
        {
            trySaveSetting(() => this.store.UpdateConfig(c => c with { AutoClose = checkBox_conf_general_gui_autoclose.Checked }));
        }

        private void numericUpDown_conf_general_gui_launch_delay_ValueChanged(object sender, EventArgs e)
        {
            if (this.refreshingConfig)
            {
                return;
            }

            trySaveSetting(() => this.store.UpdateConfig(c => c with { AutoRunDelay = (int)numericUpDown_conf_general_gui_launch_delay.Value }));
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

            if (trySaveSetting(() => this.store.UpdateConfig(c => c with { ColorMode = mode })))
            {
                log("Colour mode changes apply the next time you start the GUI.");
            }
        }

        private void textBox_conf_general_game_dir_Leave(object sender, EventArgs e)
        {
            trySave("Save settings", saveTextConfig);
        }

        /// <summary>
        /// Saves both config textboxes (on Leave, after Browse and on close; the store skips unchanged values).
        /// Throws <see cref="IOException"/> if the save fails; callers go through <see cref="trySave"/> or catch it.
        /// </summary>
        private void saveTextConfig()
        {
            string exe = this.textBox_conf_general_launcher_exe.Text.Trim();
            string gameDir = this.textBox_conf_general_game_dir.Text.Trim();
            string oldGameDir = this.store.Config.GameDir;
            this.store.UpdateConfig(c => c with { MinEdLauncherExecutable = exe, GameDir = gameDir });
            updateInstalledLabel();
            if (!string.Equals(oldGameDir, this.store.Config.GameDir, StringComparison.Ordinal))
            {
                refreshOptionPanes();
            }

            this.steamLaunchGroup.Update(this.store.Config.GameDir);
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

            trySave("Save settings", saveTextConfig);
        }
    }
}
