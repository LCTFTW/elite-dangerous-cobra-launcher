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
        private FrontierApi frontier;
        private readonly AppStore store;

        CancellationTokenSource launchCts;

        bool autoAbort = false;

        internal MainForm(AppStore store)
        {
            this.frontier = new FrontierApi();
            // Set before InitializeComponent: designer-set values can fire the config handlers.
            this.store = store;

            InitializeComponent();
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            AppConfig launcherConfig = this.store.Config;

            refreshUiData();

            string server_status = "SERVER STATUS: " + await this.frontier.getGameServerStatusStr();

            this.label_server_status.Text = server_status;

            if (launcherConfig.AutoRun)
            {
                _ = execute_launch(launcherConfig.AutoRunDelay, launcherConfig.AutoRunDelay);
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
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
            if (button_launch.Text == "CANCEL")
            {
                this.launchCts?.Cancel();
                this.autoAbort = true;
                this.button_launch.Text = "LAUNCH";
                return;
            }

            Profile selectedProfile = this.store.GetProfile(this.listBox_profiles.SelectedValue as int?);
            if (selectedProfile == null)
            {
                showInfo("Select a profile first.", "Launch");
                return;
            }

            int restartDelay = selectedProfile.AutoRestart ? selectedProfile.RestartDelay : 0;
            await execute_launch(0, this.store.Config.AutoRunDelay, restartDelay);
        }

        private static void showInfo(string message, string title)
        {
            MessageBox.Show(message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        private async Task execute_launch(int waitStart = 0, int waitClose = 5, int autoRestartDelay = 0)
        {
            AppConfig launchConfig = this.store.Config;

            Profile selectedProfile = this.store.GetProfile(this.listBox_profiles.SelectedValue as int?);
            if (selectedProfile == null)
            {
                showInfo("Select a profile first.", "Launch");
                return;
            }

            List<string> args = this.buildArgs(launchConfig, selectedProfile);
            if (args == null)
            {
                showInfo("Profile '" + selectedProfile.Name + "' has no CMDR. Edit the profile and choose one.", "Launch");
                return;
            }

            if (waitStart > 0)
            {
                this.button_launch.Text = "CANCEL";
                this.richTextBox_console.Text += "\nAutolauching profile " + selectedProfile.Name + " in " + waitStart + " seconds...\n";

                for (int i = 0; i < waitStart; i++)
                {
                    if (this.autoAbort)
                    {
                        this.richTextBox_console.Text += "\nAuto launch aborted.";
                        this.button_launch.Text = "LAUNCH";

                        return;
                    }

                    this.richTextBox_console.Text += "" + (waitStart - i) + ".";
                    await Task.Delay(1000);
                }
            }

            this.autoAbort = false;


            string startPath = Path.Combine(launchConfig.GameDir, launchConfig.MinEdLauncherExecutable);
            this.richTextBox_console.Text += "\nStarting (" + startPath + ") with: " + string.Join(" ", args) + "\n";

            var launcher = new LauncherProcess(startPath, args);
            launcher.Output += appendConsole;

            int exitCode;
            using (var cts = new CancellationTokenSource())
            {
                this.launchCts = cts;
                this.button_launch.Text = "CANCEL";

                try
                {
                    Task<int> run = launcher.RunAsync(cts.Token);

                    // Remember the last launched profile.
                    this.store.UpdateConfig(c => c with { LastProfileId = selectedProfile.Id });

                    exitCode = await run;
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
                {
                    this.richTextBox_console.Text += "\nCouldn't start min-ed-launcher: " + ex.Message + "\n";
                    this.button_launch.Text = "LAUNCH";
                    return;
                }
                finally
                {
                    this.launchCts = null;
                }
            }

            this.richTextBox_console.Text += "\nmin-ed-launcher exited: " + exitCode + "\n";
            this.button_launch.Text = "LAUNCH";

            if (launcher.WasLoginRequired)
            {
                // Never restart or auto-close after a login prompt: the user has to log in first.
                this.autoAbort = true;

                string alias = this.store.GetCmdr(selectedProfile.CmdrIndex)?.Alias ?? "?";
                string message = "Profile '" + selectedProfile.Name + "' (alias " + alias + ") isn't logged in. "
                    + "Run min-ed-launcher once manually with /frontier " + alias + " to log in, then launch again.";
                this.richTextBox_console.Text += message + "\n";
                MessageBox.Show(message, "Login required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            while (autoRestartDelay > 0 && !this.autoAbort)
            {
                await execute_launch(autoRestartDelay, 0, 0);
            }

            if (launchConfig.AutoClose)
            {
                this.button_launch.Text = "CANCEL";
                this.richTextBox_console.Text += "\nClosing in " + waitClose + " seconds...\n";

                for (int i = 0; i < waitClose; i++)
                {
                    if (autoAbort)
                    {
                        this.richTextBox_console.Text += "\nAuto close aborted.";
                        this.button_launch.Text = "LAUNCH";
                        return;
                    }

                    this.richTextBox_console.Text += "" + (waitClose - i) + "...";
                    await Task.Delay(1000);
                }

                this.Close();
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

            this.richTextBox_console.AppendText(text);
            this.richTextBox_console.ScrollToCaret();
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
