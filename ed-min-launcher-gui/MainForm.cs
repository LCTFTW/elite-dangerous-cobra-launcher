// Legacy v0.1 code: remove these lines when this file is rewritten (v0.2 plan).
#nullable disable
#pragma warning disable CS0168, CS4014, SYSLIB0014

using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Diagnostics;
using System.Threading;
using System.Xml;
using static System.Windows.Forms.LinkLabel;
using System.Net;
using System.IO;
using System.IO.Compression;

namespace ed_min_launcher_gui
{
    public partial class MainForm : Form
    {
        private readonly AppStore store;

        private enum LaunchState { Idle, CountingDown, Running, Restarting, Closing }

        private enum RunOutcome { Completed, Cancelled, LoginRequired, Failed }

        /// <summary>The console keeps at most this many characters; older text is trimmed from the top.</summary>
        private const int ConsoleMaxChars = 200_000;
        private const int ConsoleTrimToChars = 150_000;

        private LaunchState launchState = LaunchState.Idle;

        /// <summary>One per launch (countdown, runs, restarts, auto-close); Cancel and closing the form cancel it.</summary>
        private CancellationTokenSource launchCts;

        /// <summary>Set when auto-close closes the form, so closing doesn't ask for confirmation.</summary>
        private bool closingByAutoClose;

        internal MainForm(AppStore store)
        {
            // Set before InitializeComponent: designer-set values can fire the config handlers.
            this.store = store;

            InitializeComponent();
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            AppConfig launcherConfig = this.store.Config;

            refreshUiData();

            string server_status = "SERVER STATUS: " + await FrontierApi.GetServerStatusAsync();

            this.label_server_status.Text = server_status;

            if (launcherConfig.AutoRun)
            {
                // refreshLists already selected the last launched profile if it still exists.
                Profile lastProfile = this.store.GetProfile(launcherConfig.LastProfileId);
                if (lastProfile == null)
                {
                    log("Auto-launch skipped: no last launched profile.");
                    return;
                }

                await runLaunchAsync(lastProfile.Id, launcherConfig.AutoRunDelay);
            }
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
            this.textBox_conf_general_launcher_exe.Text = launcherConfig.MinEdLauncherExecutable;
            this.textBox_conf_general_game_dir.Text = launcherConfig.GameDir;
            this.checkBox_conf_general_gui_autolaunch.Checked = launcherConfig.AutoRun;
            this.checkBox_conf_general_gui_autoclose.Checked = launcherConfig.AutoClose;
            this.numericUpDown_conf_general_gui_launch_delay.Value = launcherConfig.AutoRunDelay;
        }

        /// <summary>Rebinds the three lists from the store, keeping each selection by id where possible.</summary>
        private void refreshLists()
        {
            List<KeyValuePair<int?, string>> profiles = getProfiles().ToList();
            List<KeyValuePair<int?, string>> cmdrs = getCommanders().ToList();

            // The launch list falls back to the last launched profile.
            bindList(this.listBox_profiles, profiles, (this.listBox_profiles.SelectedValue as int?) ?? this.store.Config.LastProfileId);
            bindList(this.listBox_config_profiles, profiles, this.listBox_config_profiles.SelectedValue as int?);
            bindList(this.listBox_config_cmdr, cmdrs, this.listBox_config_cmdr.SelectedValue as int?);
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

            list.SelectedIndex = index;
        }

        private Dictionary<int?, string> getCommanders()
        {
            Dictionary<int?, string> cmdrs = new Dictionary<int?, string>();

            foreach (Cmdr cmdr in this.store.Cmdrs)
            {
                cmdrs.Add(cmdr.Index, "CMDR " + cmdr.Username + " [" + cmdr.Alias + "]");
            }

            return cmdrs;
        }

        private Dictionary<int?, string> getProfiles()
        {
            Dictionary<int?, string> prof = new Dictionary<int?, string>();

            foreach (Profile profile in this.store.Profiles)
            {
                prof.Add(profile.Id, profile.Name);
            }

            return prof;
        }

        private async void button_launch_Click(object sender, EventArgs e)
        {
            if (this.launchState != LaunchState.Idle)
            {
                this.launchCts?.Cancel();
                return;
            }

            Profile selectedProfile = this.store.GetProfile(this.listBox_profiles.SelectedValue as int?);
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
                    Profile profile = this.store.GetProfile(profileId);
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

            List<string> args = this.buildArgs(config, profile);
            if (args == null)
            {
                showInfo("Profile '" + profile.Name + "' has no CMDR. Edit the profile and choose one.", "Launch");
                return RunOutcome.Failed;
            }

            setState(LaunchState.Running);

            string startPath = Path.Combine(config.GameDir, config.MinEdLauncherExecutable);
            log("Starting (" + startPath + ") with: " + string.Join(" ", args));

            var launcher = new LauncherProcess(startPath, args);
            launcher.Output += appendConsole;

            int exitCode;
            try
            {
                Task<int> run = launcher.RunAsync(token);

                // Remember the last launched profile.
                this.store.UpdateConfig(c => c with { LastProfileId = profile.Id });

                exitCode = await run;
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

            return RunOutcome.Completed;
        }

        /// <summary>Counts down in the console. False if cancelled.</summary>
        private async Task<bool> countdownAsync(string label, int seconds, CancellationToken token)
        {
            appendConsole(Environment.NewLine + label + " " + seconds + " seconds: ");
            try
            {
                for (int remaining = seconds; remaining > 0; remaining--)
                {
                    appendConsole(remaining + " ");
                    await Task.Delay(1000, token);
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

        /// <summary>The min-ed-launcher arguments, or null if the profile's CMDR is missing.</summary>
        private List<string> buildArgs(AppConfig config, Profile profile)
        {
            Cmdr cmdr = this.store.GetCmdr(profile.CmdrIndex);
            if (cmdr == null)
            {
                return null;
            }

            var args = new List<string> { "/autorun", "/autoquit", "/frontier", cmdr.Alias };

            if (config.DryRun)
            {
                args.Add("/dryrun");
            }

            if (profile.Vr)
            {
                args.Add("/vr");
            }

            if (profile.Product != null)
            {
                args.Add("/" + profile.Product);
            }

            return args;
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
            Form profileForm = new EditProfile(this.store, getCommanders());

            profileForm.ShowDialog();

            refreshLists();

        }
        private void button_config_profiles_edit_Click(object sender, EventArgs e)
        {
            Profile profile = this.store.GetProfile(this.listBox_config_profiles.SelectedValue as int?);
            if (profile == null)
            {
                showInfo("Select a profile first.", "Edit profile");
                return;
            }

            Form profileForm = new EditProfile(this.store, getCommanders(), profile);

            profileForm.ShowDialog();

            refreshLists();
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

        private void button_download_minlauncher_Click(object sender, EventArgs e)
        {
            string version = "0.12.2";
            string url = "https://github.com/rfvgyhn/min-ed-launcher/releases/download/v" + version + "/min-ed-launcher_v" + version + "_win-x64.zip";
            //Download latest?

            AppConfig conf = this.store.Config;

            if (conf.GameDir.Length < 1 || !Directory.Exists(conf.GameDir))
            {
                MessageBox.Show("Game directory not set/found.");
                return;
            }

            string temp_path = Path.Combine(this.store.FolderPath, "temp");

            if (!Directory.Exists(temp_path))
            {
                Directory.CreateDirectory(temp_path);
            }

            WebClient client = new WebClient();
            string local_path = Path.Combine(temp_path, "edml_dl.zip");
            client.DownloadFile(url, local_path);

            using (ZipArchive archive = ZipFile.OpenRead(local_path))
            {
                ZipArchiveEntry entry = archive.GetEntry("min-ed-launcher_v" + version + "_win-x64/MinEdLauncher.exe");

                if (entry != null)
                {
                    // Extract the file to the specified directory
                    string destinationPath = Path.Combine(temp_path, entry.Name);
                    entry.ExtractToFile(destinationPath, overwrite: true);

                    bool canMove = true;
                    if (File.Exists(conf.GameDir + "/" + entry.Name))
                    {
                        DialogResult result = MessageBox.Show($"File already exists in game dir, do you want to overwrite?", "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                        if (result == DialogResult.Yes)
                        {
                            File.Delete(conf.GameDir + "/" + entry.Name);
                        }
                        else
                        {
                            canMove = false;
                        }
                    }

                    if (canMove)
                    {
                        File.Move(destinationPath, $"{conf.GameDir}\\{entry.Name}");
                        this.store.UpdateConfig(c => c with { MinEdLauncherExecutable = entry.Name });
                        this.refreshUiData();
                    }

                }
                else
                {
                    MessageBox.Show($"File MinEdLauncher.exe not found in the ZIP archive.");
                }
            }

            Directory.Delete(temp_path, true);
            MessageBox.Show("MinEdLauncher downloaded successfully.");
        }

        private void button_open_config_Click(object sender, EventArgs e)
        {
            Process.Start("explorer.exe", this.store.FolderPath);
        }

        private void button_open_gamedir_Click(object sender, EventArgs e)
        {
            Process.Start("explorer.exe", this.store.Config.GameDir);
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
