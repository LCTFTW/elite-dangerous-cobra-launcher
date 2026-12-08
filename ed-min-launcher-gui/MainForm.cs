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
            this.launchCts?.Cancel();
        }

        private void refreshUiData()
        {
            AppConfig launcherConfig = this.store.Config;

            this.checkBox_conf_general_launcher_dryrun.Checked = launcherConfig.DryRun;
            this.textBox_conf_general_launcher_exe.Text = launcherConfig.MinEdLauncherExecutable;
            this.textBox_conf_general_game_dir.Text = launcherConfig.GameDir;
            this.checkBox_conf_general_gui_autolaunch.Checked = launcherConfig.AutoRun;
            this.checkBox_conf_general_gui_autoclose.Checked = launcherConfig.AutoClose;
            this.numericUpDown_conf_general_gui_launch_delay.Value = launcherConfig.AutoRunDelay;

            int selectedIndexProfiles = this.listBox_profiles.SelectedIndex;
            int selectedIndexCProfiles = this.listBox_config_profiles.SelectedIndex;
            int selectedIndexCCmdr = this.listBox_config_cmdr.SelectedIndex;

            Dictionary<int?, string> profiles = getProfiles();
            Dictionary<int?, string> cmdrs = getCommanders();


            if (launcherConfig.LastProfileId != null && selectedIndexProfiles == -1)
            {
                int l = 0;
                foreach (int key in profiles.Keys)
                {
                    if (key == launcherConfig.LastProfileId)
                    {
                        selectedIndexProfiles = l;
                    }
                    l++;
                }
            }

            if (profiles.Count > 0)
            {
                this.listBox_profiles.DataSource = new BindingSource(profiles, null);
                this.listBox_profiles.ValueMember = "Key";
                this.listBox_profiles.DisplayMember = "Value";

                if (selectedIndexProfiles != -1)
                {
                    this.listBox_profiles.SelectedIndex = selectedIndexProfiles;
                }

                this.listBox_config_profiles.DataSource = new BindingSource(profiles, null);
                this.listBox_config_profiles.ValueMember = "Key";
                this.listBox_config_profiles.DisplayMember = "Value";

                if (selectedIndexCProfiles != -1)
                {
                    this.listBox_config_profiles.SelectedIndex = selectedIndexCProfiles;
                }
            }

            if (cmdrs.Count > 0)
            {
                this.listBox_config_cmdr.DataSource = new BindingSource(cmdrs, null);
                this.listBox_config_cmdr.ValueMember = "Key";
                this.listBox_config_cmdr.DisplayMember = "Value";

                if (selectedIndexCCmdr != -1)
                {
                    this.listBox_config_cmdr.SelectedIndex = selectedIndexCCmdr;
                }
            }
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
            AppConfig launchConfig = this.store.Config;

            string profileIdString = this.listBox_profiles.GetItemText(this.listBox_profiles.SelectedValue);
            Profile selectedProfile = this.store.GetProfile(Int32.Parse(profileIdString));

            int restartDelay = 0;
            if (selectedProfile.AutoRestart)
            {
                restartDelay = selectedProfile.RestartDelay;
            }

            if (button_launch.Text == "LAUNCH")
            {
                execute_launch(0, launchConfig.AutoRunDelay, restartDelay);
            }
            else if (button_launch.Text == "CANCEL")
            {
                this.launchCts?.Cancel();
                this.autoAbort = true;
                this.button_launch.Text = "LAUNCH";

            }
            else
            {
                MessageBox.Show("Unexpected error");
            }

        }

        private async Task execute_launch(int waitStart = 0, int waitClose = 5, int autoRestartDelay = 0)
        {
            AppConfig launchConfig = this.store.Config;

            string profileIdString = this.listBox_profiles.GetItemText(this.listBox_profiles.SelectedValue);
            Profile selectedProfile = this.store.GetProfile(Int32.Parse(profileIdString));

            if (selectedProfile == null)
            {
                MessageBox.Show("Error loading profile...");
                return;
            }

            List<string> args = this.buildArgs(launchConfig, selectedProfile);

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

        private List<string> buildArgs(AppConfig config, Profile profile)
        {
            Cmdr cmdr = this.store.GetCmdr(profile.CmdrIndex);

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
            string selected = this.listBox_config_cmdr.GetItemText(this.listBox_config_cmdr.SelectedValue);

            if (!this.store.TryDeleteCmdr(Int32.Parse(selected), out IReadOnlyList<string> usedBy))
            {
                if (usedBy.Count > 0)
                {
                    MessageBox.Show("CMDR is used by profiles: " + string.Join(", ", usedBy) + ". Remove or edit those profiles first.",
                        "Can't delete CMDR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }

                return;
            }

            refreshUiData();
        }
        private void button_config_cmdr_add_Click(object sender, EventArgs e)
        {
            var AddCmdrForm = new AddCmdr(this.store);
            AddCmdrForm.ShowDialog();
            refreshUiData();
        }

        private void button_config_profiles_add_Click(object sender, EventArgs e)
        {
            Form profileForm = new EditProfile(this.store, getCommanders());

            profileForm.ShowDialog();

            refreshUiData();

        }
        private void button_config_profiles_edit_Click(object sender, EventArgs e)
        {
            KeyValuePair<int?, string> selectedProfile = (KeyValuePair<int?, string>)listBox_config_profiles.SelectedItem;

            Profile profile = this.store.GetProfile(selectedProfile.Key.Value);

            Form profileForm = new EditProfile(this.store, getCommanders(), profile);

            profileForm.ShowDialog();

            refreshUiData();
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

        private void label_server_status_Click(object sender, EventArgs e)
        {

        }

        private void lable_cmdr_Click(object sender, EventArgs e)
        {

        }

        private void splitContainer1_Panel1_Paint(object sender, PaintEventArgs e)
        {

        }

        private void tabPage2_Click(object sender, EventArgs e)
        {

        }

        private void tabPage1_Click(object sender, EventArgs e)
        {

        }

        private void tabPage2_Click_1(object sender, EventArgs e)
        {

        }

        private void tabPage1_Click_1(object sender, EventArgs e)
        {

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
            this.refreshUiData();
        }

        private void textBox_conf_general_launcher_exe_TextChanged(object sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { MinEdLauncherExecutable = textBox_conf_general_launcher_exe.Text });
            this.refreshUiData();
        }

        private void checkBox_conf_general_gui_autolaunch_CheckedChanged(object sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { AutoRun = checkBox_conf_general_gui_autolaunch.Checked });
            this.refreshUiData();
        }

        private void checkBox_conf_general_gui_autoclose_CheckedChanged(object sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { AutoClose = checkBox_conf_general_gui_autoclose.Checked });
            this.refreshUiData();
        }

        private void numericUpDown_conf_general_gui_launch_delay_ValueChanged(object sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { AutoRunDelay = (int)numericUpDown_conf_general_gui_launch_delay.Value });
            this.refreshUiData();
        }

        private void richTextBox_console_TextChanged(object sender, EventArgs e)
        {

        }

        private void listBox_config_cmdr_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void textBox_conf_general_game_dir_TextChanged(object sender, EventArgs e)
        {
            this.store.UpdateConfig(c => c with { GameDir = textBox_conf_general_game_dir.Text });
            this.refreshUiData();
        }
    }
}
