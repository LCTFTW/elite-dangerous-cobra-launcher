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

namespace ed_min_launcher_gui
{
    public partial class MainForm : Form
    {
        private FrontierApi frontier;
        private ConfigManager configManager;
        private CmdrManager cmdrManager;
        private ProfileManager profileManager;

        Process activeLauncher;

        bool autoAbort = false;

        public MainForm()
        {
            this.frontier = new FrontierApi();
            this.configManager = new ConfigManager();
            this.cmdrManager = new CmdrManager(this.configManager);
            this.profileManager = new ProfileManager(this.configManager);

            InitializeComponent();
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            Config launcherConfig = this.configManager.getLauncherConfig();

            refreshUiData();

            string server_status = "SERVER STATUS: " + await this.frontier.getGameServerStatusStr();

            this.label_server_status.Text = server_status;

            if (launcherConfig.autoRun)
            {
                execute_launch(launcherConfig.autoRunDelay, launcherConfig.autoRunDelay);
            }
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            if (this.activeLauncher != null && !this.activeLauncher.HasExited)
            {
                this.activeLauncher.Kill();
            }
        }

        private void refreshUiData()
        {
            Config launcherConfig = this.configManager.getLauncherConfig();

            this.checkBox_conf_general_launcher_dryrun.Checked = launcherConfig.dryRun;
            this.textBox_conf_general_launcher_exe.Text = launcherConfig.minEdLauncherExecutable;
            this.checkBox_conf_general_gui_autolaunch.Checked = launcherConfig.autoRun;
            this.checkBox_conf_general_gui_autoclose.Checked = launcherConfig.autoClose;
            this.numericUpDown_conf_general_gui_launch_delay.Value = launcherConfig.autoRunDelay;

            int selectedIndexProfiles = this.listBox_profiles.SelectedIndex;
            int selectedIndexCProfiles = this.listBox_config_profiles.SelectedIndex;
            int selectedIndexCCmdr = this.listBox_config_cmdr.SelectedIndex;

            Dictionary<int?, string> profiles = getProfiles();
            Dictionary<int?, string> cmdrs = getCommanders();


            if (launcherConfig.lastProfileId != null && selectedIndexProfiles == -1)
            {
                int l = 0;
                foreach (int key in profiles.Keys)
                {
                    if (key == launcherConfig.lastProfileId)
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

            //List<string> names = new List<string>();

            List<Cmdr> commanders = this.cmdrManager.getCmdrs();

            //Convert to names for now
            foreach (Cmdr cmdr in commanders) {
                if (cmdr.index != null)
                {
                    cmdrs.Add(cmdr.index, "CMDR " + cmdr.username + " ["+ cmdr.alias + "]");
                }
            }

            return cmdrs;
        }

        private Dictionary<int?, string> getProfiles()
        {
            Dictionary<int?, string> prof = new Dictionary<int?, string>();

            //List<string> names = new List<string>();
            List<Profile> profiles = this.profileManager.GetProfiles();

            foreach (Profile profile in profiles)
            {
                if (profile.id != null)
                {
                    prof.Add(profile.id, profile.name);
                }
            }

            return prof;
        }

        private async void button_launch_Click(object sender, EventArgs e)
        {
            Config launchConfig = this.configManager.getLauncherConfig();

            if (button_launch.Text == "LAUNCH")
            {
                execute_launch(0, launchConfig.autoRunDelay);
            } else if (button_launch.Text == "CANCEL")
            {
           
                if (this.activeLauncher != null && !this.activeLauncher.HasExited)
                {
                    this.activeLauncher.Kill();
                }

                this.autoAbort = true;
                this.button_launch.Text = "LAUNCH";

            } else
            {
                MessageBox.Show("Unexpected error");
            }
            
        }

        private async void execute_launch(int waitStart = 0, int waitClose = 5)
        {
            Config launchConfig = this.configManager.getLauncherConfig();

            string profileIdString = this.listBox_profiles.GetItemText(this.listBox_profiles.SelectedValue);
            Profile selectedProfile = this.profileManager.getProfileById(Int32.Parse(profileIdString));

            if (selectedProfile == null)
            {
                MessageBox.Show("Error loading profile...");
                return;
            }

            // Set last lauched profile
            launchConfig.lastProfileId = selectedProfile.id;


            Cmdr cmdr = this.cmdrManager.getCmdrByIndex(selectedProfile.CmdrIndex.Value);

            string args = this.buildArgs(launchConfig, selectedProfile);

            if (waitStart > 0)
            {
                this.button_launch.Text = "CANCEL";
                this.richTextBox_console.Text += "\nAutolauching profile " + selectedProfile.name + " in " + waitStart + " seconds...\n";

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



            this.richTextBox_console.Text += "\nStarting (" + launchConfig.minEdLauncherExecutable + ") with: " + args + "\n";

            Process minLauncher = new Process();
            minLauncher.StartInfo.FileName = launchConfig.minEdLauncherExecutable;
            //minLauncher.StartInfo.Arguments = "/autorun /autoquit /edo /frontier " + cmdr.alias +" /dryrun";
            minLauncher.StartInfo.Arguments = args;
            minLauncher.StartInfo.UseShellExecute = false;
            minLauncher.StartInfo.CreateNoWindow = true;
            minLauncher.StartInfo.RedirectStandardOutput = true;

            this.activeLauncher = minLauncher;

            minLauncher.Start();

            this.configManager.setLauncherConfig(launchConfig);

            await Task.Run(() => updateConsoleWhileRunning());

            if (launchConfig.autoClose)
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

        private string buildArgs(Config config, Profile profile)
        {
            Cmdr cmdr = this.cmdrManager.getCmdrByIndex(profile.CmdrIndex.Value);

            string args = "/autorun /autoquit /frontier " + cmdr.alias;

            if (config.dryRun)
            {
                args += " /dryrun";
            }

            if (profile.product != null)
            {
                args += " /" + profile.product;
            }

            return args;
        }

        private void updateConsoleWhileRunning()
        {
            if (this.activeLauncher == null) return;

            //string oldButtonValue = "";
            //string newButtonValue = "CANCEL";

            this.Invoke(new MethodInvoker(delegate ()
            {
                //this.richTextBox_console.Clear();
                //this.button_launch.Enabled = false;

                //oldButtonValue = this.button_launch.Text;
                this.button_launch.Text = "CANCEL";
            }));


            while (!this.activeLauncher.HasExited)
            {
                string line = this.activeLauncher.StandardOutput.ReadLine();

                if (line == "Press any key to quit...")
                {
                    this.activeLauncher.Kill();
                    break;
                }

                this.Invoke(new MethodInvoker(delegate ()
                {
                    this.richTextBox_console.Text += line + "\n";

                    this.richTextBox_console.SelectionStart = this.richTextBox_console.Text.Length;
                    this.richTextBox_console.ScrollToCaret();
                }));
            }

            this.Invoke(new MethodInvoker(delegate ()
            {
                this.richTextBox_console.Text += "min-ed-launcher exited: " + this.activeLauncher.ExitCode.ToString();
                //this.button_launch.Enabled = true;
                //this.button_launch.Text = oldButtonValue;
                this.button_launch.Text = "LAUNCH";
            }));
        }

        private void button_config_cmdr_delete_Click(object sender, EventArgs e)
        {
            string selected = this.listBox_config_cmdr.GetItemText(this.listBox_config_cmdr.SelectedValue);
            Cmdr cmdr = this.cmdrManager.getCmdrByIndex(Int32.Parse(selected));

            this.cmdrManager.deleteCmdr(cmdr);
            refreshUiData();
        }
        private void button_config_cmdr_add_Click(object sender, EventArgs e)
        {
            var AddCmdrForm = new AddCmdr();
            AddCmdrForm.ShowDialog();
            refreshUiData();
        }

        private void button_config_profiles_add_Click(object sender, EventArgs e)
        {
            Form profileForm = new EditProfile(getCommanders());

            profileForm.ShowDialog();

            refreshUiData();

        }
        private void button_config_profiles_edit_Click(object sender, EventArgs e)
        {
            KeyValuePair<int?, string> selectedProfile = (KeyValuePair<int?, string>) listBox_config_profiles.SelectedItem;

            Profile profile = this.profileManager.getProfileById(selectedProfile.Key.Value);

            Form profileForm = new EditProfile(getCommanders(), profile);

            profileForm.ShowDialog();

            refreshUiData();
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
            Process.Start("explorer.exe", this.configManager.configFolder);
        }

        private void checkBox_conf_general_launcher_dryrun_CheckedChanged(object sender, EventArgs e)
        {
            Config c = this.configManager.getLauncherConfig();
            c.dryRun = checkBox_conf_general_launcher_dryrun.Checked;

            this.configManager.setLauncherConfig(c);
            this.refreshUiData();
        }

        private void textBox_conf_general_launcher_exe_TextChanged(object sender, EventArgs e)
        {
            Config c = this.configManager.getLauncherConfig();
            c.minEdLauncherExecutable = textBox_conf_general_launcher_exe.Text;

            this.configManager.setLauncherConfig(c);
            this.refreshUiData();
        }

        private void checkBox_conf_general_gui_autolaunch_CheckedChanged(object sender, EventArgs e)
        {
            Config c = this.configManager.getLauncherConfig();
            c.autoRun = checkBox_conf_general_gui_autolaunch.Checked;

            this.configManager.setLauncherConfig(c);
            this.refreshUiData();
        }

        private void checkBox_conf_general_gui_autoclose_CheckedChanged(object sender, EventArgs e)
        {
            Config c = this.configManager.getLauncherConfig();
            c.autoClose = checkBox_conf_general_gui_autoclose.Checked;

            this.configManager.setLauncherConfig(c);
            this.refreshUiData();
        }

        private void numericUpDown_conf_general_gui_launch_delay_ValueChanged(object sender, EventArgs e)
        {
            Config c = this.configManager.getLauncherConfig();
            c.autoRunDelay = (int)numericUpDown_conf_general_gui_launch_delay.Value;

            this.configManager.setLauncherConfig(c);
            this.refreshUiData();
        }
    }
}
