namespace ed_min_launcher_gui
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.GroupBox groupBox_conf_general_gui;
            System.Windows.Forms.Label label_launch_delay;
            System.Windows.Forms.Label label_color_mode;
            System.Windows.Forms.GroupBox groupBox_conf_general_launcher;
            System.Windows.Forms.Label label_exe;
            System.Windows.Forms.Label label_config_profiles;
            System.Windows.Forms.Label label_config_cmdrs;
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.numericUpDown_conf_general_gui_launch_delay = new System.Windows.Forms.NumericUpDown();
            this.checkBox_conf_general_gui_autoclose = new System.Windows.Forms.CheckBox();
            this.comboBox_conf_general_gui_color_mode = new System.Windows.Forms.ComboBox();
            this.checkBox_conf_general_gui_hide_tokens = new System.Windows.Forms.CheckBox();
            this.checkBox_conf_general_gui_log_to_file = new System.Windows.Forms.CheckBox();
            this.button_conf_general_gui_open_logs = new System.Windows.Forms.Button();
            this.checkBox_conf_general_gui_autolaunch = new System.Windows.Forms.CheckBox();
            this.button_download_minlauncher = new System.Windows.Forms.Button();
            this.comboBox_minlauncher_version = new System.Windows.Forms.ComboBox();
            this.button_refresh_versions = new System.Windows.Forms.Button();
            this.label_minlauncher_installed = new System.Windows.Forms.Label();
            this.textBox_conf_general_game_dir = new System.Windows.Forms.TextBox();
            this.button_browse_gamedir = new System.Windows.Forms.Button();
            this.label_gamedir = new System.Windows.Forms.Label();
            this.textBox_conf_general_launcher_exe = new System.Windows.Forms.TextBox();
            this.checkBox_conf_general_launcher_dryrun = new System.Windows.Forms.CheckBox();
            this.launchPanel = new ed_min_launcher_gui.LaunchPanel();
            this.richTextBox_console = new System.Windows.Forms.RichTextBox();
            this.splitContainer1 = new System.Windows.Forms.SplitContainer();
            this.tabControl1 = new System.Windows.Forms.TabControl();
            this.tabPage_console = new System.Windows.Forms.TabPage();
            this.tabPage_config = new System.Windows.Forms.TabPage();
            this.tabControl_config = new System.Windows.Forms.TabControl();
            this.tabPage_config_general = new System.Windows.Forms.TabPage();
            this.button_open_gamedir = new System.Windows.Forms.Button();
            this.button_open_config = new System.Windows.Forms.Button();
            this.button_open_secondary = new System.Windows.Forms.Button();
            this.label_open_secondary = new System.Windows.Forms.Label();
            this.label_version = new System.Windows.Forms.Label();
            this.tabPage_config_profiles = new System.Windows.Forms.TabPage();
            this.button_config_profiles_edit = new System.Windows.Forms.Button();
            this.button_config_profiles_clone = new System.Windows.Forms.Button();
            this.button_config_profiles_up = new System.Windows.Forms.Button();
            this.button_config_profiles_down = new System.Windows.Forms.Button();
            this.listBox_config_profiles = new System.Windows.Forms.ListBox();
            this.button_config_profiles_add = new System.Windows.Forms.Button();
            this.button_config_profiles_delete = new System.Windows.Forms.Button();
            this.listBox_config_cmdr = new System.Windows.Forms.ListBox();
            this.button_config_cmdr_add = new System.Windows.Forms.Button();
            this.button_config_cmdr_delete = new System.Windows.Forms.Button();
            this.button_config_cmdr_login = new System.Windows.Forms.Button();
            this.button_config_cmdr_rename = new System.Windows.Forms.Button();
            this.tabPage_config_bindings = new System.Windows.Forms.TabPage();
            this.tabPage_config_graphics = new System.Windows.Forms.TabPage();
            groupBox_conf_general_gui = new System.Windows.Forms.GroupBox();
            label_color_mode = new System.Windows.Forms.Label();
            label_launch_delay = new System.Windows.Forms.Label();
            groupBox_conf_general_launcher = new System.Windows.Forms.GroupBox();
            label_exe = new System.Windows.Forms.Label();
            label_config_profiles = new System.Windows.Forms.Label();
            label_config_cmdrs = new System.Windows.Forms.Label();
            groupBox_conf_general_gui.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDown_conf_general_gui_launch_delay)).BeginInit();
            groupBox_conf_general_launcher.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).BeginInit();
            this.splitContainer1.Panel1.SuspendLayout();
            this.splitContainer1.Panel2.SuspendLayout();
            this.splitContainer1.SuspendLayout();
            this.tabControl1.SuspendLayout();
            this.tabPage_console.SuspendLayout();
            this.tabPage_config.SuspendLayout();
            this.tabControl_config.SuspendLayout();
            this.tabPage_config_general.SuspendLayout();
            this.tabPage_config_profiles.SuspendLayout();
            this.tabPage_config_bindings.SuspendLayout();
            this.tabPage_config_graphics.SuspendLayout();
            this.SuspendLayout();
            // 
            // groupBox_conf_general_gui
            // 
            groupBox_conf_general_gui.Controls.Add(this.checkBox_conf_general_gui_hide_tokens);
            groupBox_conf_general_gui.Controls.Add(this.checkBox_conf_general_gui_log_to_file);
            groupBox_conf_general_gui.Controls.Add(this.button_conf_general_gui_open_logs);
            groupBox_conf_general_gui.Controls.Add(label_color_mode);
            groupBox_conf_general_gui.Controls.Add(this.comboBox_conf_general_gui_color_mode);
            groupBox_conf_general_gui.Controls.Add(label_launch_delay);
            groupBox_conf_general_gui.Controls.Add(this.numericUpDown_conf_general_gui_launch_delay);
            groupBox_conf_general_gui.Controls.Add(this.checkBox_conf_general_gui_autoclose);
            groupBox_conf_general_gui.Controls.Add(this.checkBox_conf_general_gui_autolaunch);
            groupBox_conf_general_gui.Location = new System.Drawing.Point(3, 6);
            groupBox_conf_general_gui.Name = "groupBox_conf_general_gui";
            groupBox_conf_general_gui.Size = new System.Drawing.Size(788, 100);
            groupBox_conf_general_gui.TabIndex = 0;
            groupBox_conf_general_gui.TabStop = false;
            groupBox_conf_general_gui.Text = "Cobra Launcher";
            // 
            // label_launch_delay
            // 
            label_launch_delay.AutoSize = true;
            label_launch_delay.Location = new System.Drawing.Point(56, 65);
            label_launch_delay.Name = "label_launch_delay";
            label_launch_delay.Size = new System.Drawing.Size(171, 13);
            label_launch_delay.TabIndex = 3;
            label_launch_delay.Text = "Auto launch/close delay in seconds (launch: at least 5)";
            // 
            // label_color_mode
            // 
            label_color_mode.AutoSize = true;
            label_color_mode.Location = new System.Drawing.Point(400, 21);
            label_color_mode.Name = "label_color_mode";
            label_color_mode.Size = new System.Drawing.Size(63, 13);
            label_color_mode.TabIndex = 4;
            label_color_mode.Text = "Colour mode";
            // 
            // comboBox_conf_general_gui_color_mode
            // 
            this.comboBox_conf_general_gui_color_mode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_conf_general_gui_color_mode.FormattingEnabled = true;
            this.comboBox_conf_general_gui_color_mode.Items.AddRange(new object[] {
            "System",
            "Light",
            "Dark"});
            this.comboBox_conf_general_gui_color_mode.Location = new System.Drawing.Point(472, 17);
            this.comboBox_conf_general_gui_color_mode.Name = "comboBox_conf_general_gui_color_mode";
            this.comboBox_conf_general_gui_color_mode.Size = new System.Drawing.Size(121, 21);
            this.comboBox_conf_general_gui_color_mode.TabIndex = 5;
            this.comboBox_conf_general_gui_color_mode.SelectedIndexChanged += new System.EventHandler(this.comboBox_conf_general_gui_color_mode_SelectedIndexChanged);
            // 
            // checkBox_conf_general_gui_hide_tokens
            // 
            this.checkBox_conf_general_gui_hide_tokens.AutoSize = true;
            this.checkBox_conf_general_gui_hide_tokens.Location = new System.Drawing.Point(403, 46);
            this.checkBox_conf_general_gui_hide_tokens.Name = "checkBox_conf_general_gui_hide_tokens";
            this.checkBox_conf_general_gui_hide_tokens.Size = new System.Drawing.Size(190, 17);
            this.checkBox_conf_general_gui_hide_tokens.TabIndex = 6;
            this.checkBox_conf_general_gui_hide_tokens.Text = "Hide login tokens in the console (the log file always hides them)";
            this.checkBox_conf_general_gui_hide_tokens.UseVisualStyleBackColor = true;
            this.checkBox_conf_general_gui_hide_tokens.CheckedChanged += new System.EventHandler(this.checkBox_conf_general_gui_hide_tokens_CheckedChanged);
            // 
            // checkBox_conf_general_gui_log_to_file
            // 
            this.checkBox_conf_general_gui_log_to_file.AutoSize = true;
            this.checkBox_conf_general_gui_log_to_file.Location = new System.Drawing.Point(403, 69);
            this.checkBox_conf_general_gui_log_to_file.Name = "checkBox_conf_general_gui_log_to_file";
            this.checkBox_conf_general_gui_log_to_file.Size = new System.Drawing.Size(170, 17);
            this.checkBox_conf_general_gui_log_to_file.TabIndex = 7;
            this.checkBox_conf_general_gui_log_to_file.Text = "Write the console to a log file";
            this.checkBox_conf_general_gui_log_to_file.UseVisualStyleBackColor = true;
            this.checkBox_conf_general_gui_log_to_file.CheckedChanged += new System.EventHandler(this.checkBox_conf_general_gui_log_to_file_CheckedChanged);
            // 
            // button_conf_general_gui_open_logs
            // 
            this.button_conf_general_gui_open_logs.Location = new System.Drawing.Point(610, 65);
            this.button_conf_general_gui_open_logs.Name = "button_conf_general_gui_open_logs";
            this.button_conf_general_gui_open_logs.Size = new System.Drawing.Size(110, 23);
            this.button_conf_general_gui_open_logs.TabIndex = 8;
            this.button_conf_general_gui_open_logs.Text = "Open log folder";
            this.button_conf_general_gui_open_logs.UseVisualStyleBackColor = true;
            this.button_conf_general_gui_open_logs.Click += new System.EventHandler(this.button_conf_general_gui_open_logs_Click);
            // 
            // numericUpDown_conf_general_gui_launch_delay
            // 
            this.numericUpDown_conf_general_gui_launch_delay.Location = new System.Drawing.Point(7, 62);
            this.numericUpDown_conf_general_gui_launch_delay.Maximum = new decimal(new int[] {
            60,
            0,
            0,
            0});
            this.numericUpDown_conf_general_gui_launch_delay.Name = "numericUpDown_conf_general_gui_launch_delay";
            this.numericUpDown_conf_general_gui_launch_delay.Size = new System.Drawing.Size(42, 20);
            this.numericUpDown_conf_general_gui_launch_delay.TabIndex = 2;
            this.numericUpDown_conf_general_gui_launch_delay.ValueChanged += new System.EventHandler(this.numericUpDown_conf_general_gui_launch_delay_ValueChanged);
            // 
            // checkBox_conf_general_gui_autoclose
            // 
            this.checkBox_conf_general_gui_autoclose.AutoSize = true;
            this.checkBox_conf_general_gui_autoclose.Location = new System.Drawing.Point(7, 39);
            this.checkBox_conf_general_gui_autoclose.Name = "checkBox_conf_general_gui_autoclose";
            this.checkBox_conf_general_gui_autoclose.Size = new System.Drawing.Size(183, 17);
            this.checkBox_conf_general_gui_autoclose.TabIndex = 1;
            this.checkBox_conf_general_gui_autoclose.Text = "Auto close Cobra Launcher when the game closes";
            this.checkBox_conf_general_gui_autoclose.UseVisualStyleBackColor = true;
            this.checkBox_conf_general_gui_autoclose.CheckedChanged += new System.EventHandler(this.checkBox_conf_general_gui_autoclose_CheckedChanged);
            // 
            // checkBox_conf_general_gui_autolaunch
            // 
            this.checkBox_conf_general_gui_autolaunch.AutoSize = true;
            this.checkBox_conf_general_gui_autolaunch.Location = new System.Drawing.Point(7, 20);
            this.checkBox_conf_general_gui_autolaunch.Name = "checkBox_conf_general_gui_autolaunch";
            this.checkBox_conf_general_gui_autolaunch.Size = new System.Drawing.Size(133, 17);
            this.checkBox_conf_general_gui_autolaunch.TabIndex = 0;
            this.checkBox_conf_general_gui_autolaunch.Text = "Auto launch last profile";
            this.checkBox_conf_general_gui_autolaunch.UseVisualStyleBackColor = true;
            this.checkBox_conf_general_gui_autolaunch.CheckedChanged += new System.EventHandler(this.checkBox_conf_general_gui_autolaunch_CheckedChanged);
            // 
            // groupBox_conf_general_launcher
            // 
            groupBox_conf_general_launcher.Controls.Add(this.button_download_minlauncher);
            groupBox_conf_general_launcher.Controls.Add(this.comboBox_minlauncher_version);
            groupBox_conf_general_launcher.Controls.Add(this.button_refresh_versions);
            groupBox_conf_general_launcher.Controls.Add(this.label_minlauncher_installed);
            groupBox_conf_general_launcher.Controls.Add(this.textBox_conf_general_game_dir);
            groupBox_conf_general_launcher.Controls.Add(this.button_browse_gamedir);
            groupBox_conf_general_launcher.Controls.Add(label_exe);
            groupBox_conf_general_launcher.Controls.Add(this.label_gamedir);
            groupBox_conf_general_launcher.Controls.Add(this.textBox_conf_general_launcher_exe);
            groupBox_conf_general_launcher.Controls.Add(this.checkBox_conf_general_launcher_dryrun);
            groupBox_conf_general_launcher.Location = new System.Drawing.Point(3, 112);
            groupBox_conf_general_launcher.Name = "groupBox_conf_general_launcher";
            groupBox_conf_general_launcher.Size = new System.Drawing.Size(788, 137);
            groupBox_conf_general_launcher.TabIndex = 2;
            groupBox_conf_general_launcher.TabStop = false;
            groupBox_conf_general_launcher.Text = "Game and min-ed-launcher";
            // 
            // button_download_minlauncher
            // 
            this.button_download_minlauncher.Location = new System.Drawing.Point(637, 107);
            this.button_download_minlauncher.Name = "button_download_minlauncher";
            this.button_download_minlauncher.Size = new System.Drawing.Size(145, 23);
            this.button_download_minlauncher.TabIndex = 6;
            this.button_download_minlauncher.Text = "Install selected version";
            this.button_download_minlauncher.UseVisualStyleBackColor = true;
            this.button_download_minlauncher.Click += new System.EventHandler(this.button_download_minlauncher_Click);
            // 
            // comboBox_minlauncher_version
            // 
            this.comboBox_minlauncher_version.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_minlauncher_version.FormattingEnabled = true;
            this.comboBox_minlauncher_version.Location = new System.Drawing.Point(356, 108);
            this.comboBox_minlauncher_version.Name = "comboBox_minlauncher_version";
            this.comboBox_minlauncher_version.Size = new System.Drawing.Size(195, 21);
            this.comboBox_minlauncher_version.TabIndex = 8;
            // 
            // button_refresh_versions
            // 
            this.button_refresh_versions.Location = new System.Drawing.Point(556, 107);
            this.button_refresh_versions.Name = "button_refresh_versions";
            this.button_refresh_versions.Size = new System.Drawing.Size(75, 23);
            this.button_refresh_versions.TabIndex = 9;
            this.button_refresh_versions.Text = "Refresh";
            this.button_refresh_versions.UseVisualStyleBackColor = true;
            this.button_refresh_versions.Click += new System.EventHandler(this.button_refresh_versions_Click);
            // 
            // label_minlauncher_installed
            // 
            this.label_minlauncher_installed.AutoSize = true;
            this.label_minlauncher_installed.Location = new System.Drawing.Point(212, 112);
            this.label_minlauncher_installed.Name = "label_minlauncher_installed";
            this.label_minlauncher_installed.Size = new System.Drawing.Size(100, 13);
            this.label_minlauncher_installed.TabIndex = 10;
            this.label_minlauncher_installed.Text = "Installed: -";
            // 
            // textBox_conf_general_game_dir
            // 
            this.textBox_conf_general_game_dir.Location = new System.Drawing.Point(9, 32);
            this.textBox_conf_general_game_dir.Name = "textBox_conf_general_game_dir";
            this.textBox_conf_general_game_dir.Size = new System.Drawing.Size(692, 20);
            this.textBox_conf_general_game_dir.TabIndex = 4;
            this.textBox_conf_general_game_dir.Leave += new System.EventHandler(this.textBox_conf_general_game_dir_Leave);
            // 
            // button_browse_gamedir
            // 
            this.button_browse_gamedir.Location = new System.Drawing.Point(707, 30);
            this.button_browse_gamedir.Name = "button_browse_gamedir";
            this.button_browse_gamedir.Size = new System.Drawing.Size(75, 23);
            this.button_browse_gamedir.TabIndex = 7;
            this.button_browse_gamedir.Text = "Browse...";
            this.button_browse_gamedir.UseVisualStyleBackColor = true;
            this.button_browse_gamedir.Click += new System.EventHandler(this.button_browse_gamedir_Click);
            // 
            // label_exe
            // 
            label_exe.AutoSize = true;
            label_exe.Location = new System.Drawing.Point(6, 65);
            label_exe.Name = "label_exe";
            label_exe.Size = new System.Drawing.Size(137, 13);
            label_exe.TabIndex = 2;
            label_exe.Text = "min-ed-launcher program";
            // 
            // label_gamedir
            // 
            this.label_gamedir.AutoSize = true;
            this.label_gamedir.Location = new System.Drawing.Point(6, 16);
            this.label_gamedir.Name = "label_gamedir";
            this.label_gamedir.Size = new System.Drawing.Size(127, 13);
            this.label_gamedir.TabIndex = 5;
            this.label_gamedir.Text = "Game folder";
            // 
            // textBox_conf_general_launcher_exe
            // 
            this.textBox_conf_general_launcher_exe.Location = new System.Drawing.Point(9, 81);
            this.textBox_conf_general_launcher_exe.Name = "textBox_conf_general_launcher_exe";
            this.textBox_conf_general_launcher_exe.Size = new System.Drawing.Size(773, 20);
            this.textBox_conf_general_launcher_exe.TabIndex = 1;
            this.textBox_conf_general_launcher_exe.Leave += new System.EventHandler(this.textBox_conf_general_launcher_exe_Leave);
            // 
            // checkBox_conf_general_launcher_dryrun
            // 
            this.checkBox_conf_general_launcher_dryrun.AutoSize = true;
            this.checkBox_conf_general_launcher_dryrun.Location = new System.Drawing.Point(9, 111);
            this.checkBox_conf_general_launcher_dryrun.Name = "checkBox_conf_general_launcher_dryrun";
            this.checkBox_conf_general_launcher_dryrun.Size = new System.Drawing.Size(60, 17);
            this.checkBox_conf_general_launcher_dryrun.TabIndex = 0;
            this.checkBox_conf_general_launcher_dryrun.Text = "Dry run (don't start the game)";
            this.checkBox_conf_general_launcher_dryrun.UseVisualStyleBackColor = true;
            this.checkBox_conf_general_launcher_dryrun.CheckedChanged += new System.EventHandler(this.checkBox_conf_general_launcher_dryrun_CheckedChanged);
            // 
            // launchPanel
            // 
            this.launchPanel.Dock = System.Windows.Forms.DockStyle.Fill;
            this.launchPanel.Location = new System.Drawing.Point(0, 0);
            this.launchPanel.Name = "launchPanel";
            this.launchPanel.Size = new System.Drawing.Size(819, 169);
            this.launchPanel.TabIndex = 0;
            // 
            // richTextBox_console
            // 
            this.richTextBox_console.BackColor = System.Drawing.Color.Black;
            this.richTextBox_console.Dock = System.Windows.Forms.DockStyle.Fill;
            this.richTextBox_console.ForeColor = System.Drawing.Color.White;
            this.richTextBox_console.Location = new System.Drawing.Point(3, 3);
            this.richTextBox_console.Name = "richTextBox_console";
            this.richTextBox_console.ReadOnly = true;
            this.richTextBox_console.ScrollBars = System.Windows.Forms.RichTextBoxScrollBars.Vertical;
            this.richTextBox_console.Size = new System.Drawing.Size(805, 549);
            this.richTextBox_console.TabIndex = 12;
            this.richTextBox_console.Text = "Console";
            // 
            // splitContainer1
            // 
            this.splitContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.splitContainer1.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            this.splitContainer1.Location = new System.Drawing.Point(0, 0);
            this.splitContainer1.Name = "splitContainer1";
            this.splitContainer1.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // splitContainer1.Panel1
            // 
            this.splitContainer1.Panel1.Controls.Add(this.tabControl1);
            this.splitContainer1.Panel1.RightToLeft = System.Windows.Forms.RightToLeft.No;
            // 
            // splitContainer1.Panel2
            // 
            this.splitContainer1.Panel2.Controls.Add(this.launchPanel);
            this.splitContainer1.Panel2.RightToLeft = System.Windows.Forms.RightToLeft.No;
            this.splitContainer1.RightToLeft = System.Windows.Forms.RightToLeft.No;
            this.splitContainer1.Size = new System.Drawing.Size(819, 754);
            this.splitContainer1.SplitterDistance = 581;
            this.splitContainer1.TabIndex = 15;
            // 
            // tabControl1
            // 
            this.tabControl1.Controls.Add(this.tabPage_console);
            this.tabControl1.Controls.Add(this.tabPage_config);
            this.tabControl1.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl1.Location = new System.Drawing.Point(0, 0);
            this.tabControl1.Name = "tabControl1";
            this.tabControl1.SelectedIndex = 0;
            this.tabControl1.SelectedIndexChanged += new System.EventHandler(this.tabControl1_SelectedIndexChanged);
            this.tabControl1.Size = new System.Drawing.Size(819, 581);
            this.tabControl1.TabIndex = 0;
            // 
            // tabPage_console
            // 
            this.tabPage_console.Controls.Add(this.richTextBox_console);
            this.tabPage_console.Location = new System.Drawing.Point(4, 22);
            this.tabPage_console.Name = "tabPage_console";
            this.tabPage_console.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage_console.Size = new System.Drawing.Size(811, 555);
            this.tabPage_console.TabIndex = 0;
            this.tabPage_console.Text = "Console";
            this.tabPage_console.UseVisualStyleBackColor = true;
            // 
            // tabPage_config
            // 
            this.tabPage_config.Controls.Add(this.tabControl_config);
            this.tabPage_config.Location = new System.Drawing.Point(4, 22);
            this.tabPage_config.Name = "tabPage_config";
            this.tabPage_config.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage_config.Size = new System.Drawing.Size(811, 555);
            this.tabPage_config.TabIndex = 1;
            this.tabPage_config.Text = "Configuration";
            this.tabPage_config.UseVisualStyleBackColor = true;
            // 
            // tabControl_config
            // 
            this.tabControl_config.Controls.Add(this.tabPage_config_general);
            this.tabControl_config.Controls.Add(this.tabPage_config_profiles);
            this.tabControl_config.Controls.Add(this.tabPage_config_bindings);
            this.tabControl_config.Controls.Add(this.tabPage_config_graphics);
            this.tabControl_config.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl_config.Location = new System.Drawing.Point(3, 3);
            this.tabControl_config.Name = "tabControl_config";
            this.tabControl_config.SelectedIndex = 0;
            this.tabControl_config.Size = new System.Drawing.Size(805, 549);
            this.tabControl_config.TabIndex = 0;
            // 
            // tabPage_config_general
            // 
            this.tabPage_config_general.Controls.Add(this.button_open_gamedir);
            this.tabPage_config_general.Controls.Add(groupBox_conf_general_launcher);
            this.tabPage_config_general.Controls.Add(this.button_open_config);
            this.tabPage_config_general.Controls.Add(groupBox_conf_general_gui);
            this.tabPage_config_general.Controls.Add(this.button_open_secondary);
            this.tabPage_config_general.Controls.Add(this.label_open_secondary);
            this.tabPage_config_general.Controls.Add(this.label_version);
            this.tabPage_config_general.Location = new System.Drawing.Point(4, 22);
            this.tabPage_config_general.Name = "tabPage_config_general";
            this.tabPage_config_general.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage_config_general.Size = new System.Drawing.Size(797, 523);
            this.tabPage_config_general.TabIndex = 0;
            this.tabPage_config_general.Text = "General";
            this.tabPage_config_general.UseVisualStyleBackColor = true;
            // 
            // button_open_gamedir
            // 
            this.button_open_gamedir.Location = new System.Drawing.Point(535, 494);
            this.button_open_gamedir.Name = "button_open_gamedir";
            this.button_open_gamedir.Size = new System.Drawing.Size(125, 23);
            this.button_open_gamedir.TabIndex = 3;
            this.button_open_gamedir.Text = "Open game folder";
            this.button_open_gamedir.UseVisualStyleBackColor = true;
            this.button_open_gamedir.Click += new System.EventHandler(this.button_open_gamedir_Click);
            // 
            // button_open_config
            // 
            this.button_open_config.Location = new System.Drawing.Point(666, 494);
            this.button_open_config.Name = "button_open_config";
            this.button_open_config.Size = new System.Drawing.Size(125, 23);
            this.button_open_config.TabIndex = 1;
            this.button_open_config.Text = "Open settings folder";
            this.button_open_config.UseVisualStyleBackColor = true;
            this.button_open_config.Click += new System.EventHandler(this.button_open_config_Click);
            //
            // button_open_secondary
            //
            this.button_open_secondary.Location = new System.Drawing.Point(3, 494);
            this.button_open_secondary.Name = "button_open_secondary";
            this.button_open_secondary.Size = new System.Drawing.Size(150, 23);
            this.button_open_secondary.TabIndex = 4;
            this.button_open_secondary.Text = "Open secondary window";
            this.button_open_secondary.UseVisualStyleBackColor = true;
            this.button_open_secondary.Click += new System.EventHandler(this.button_open_secondary_Click);
            //
            // label_open_secondary
            //
            this.label_open_secondary.Location = new System.Drawing.Point(159, 491);
            this.label_open_secondary.Name = "label_open_secondary";
            this.label_open_secondary.Size = new System.Drawing.Size(370, 30);
            this.label_open_secondary.TabIndex = 5;
            this.label_open_secondary.Text = "Launches a second account at the same time. Settings, sets and companion apps stay in this window.";
            this.label_open_secondary.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            //
            // label_version
            //
            this.label_version.Location = new System.Drawing.Point(535, 470);
            this.label_version.Name = "label_version";
            this.label_version.Size = new System.Drawing.Size(256, 18);
            this.label_version.TabIndex = 6;
            this.label_version.Text = "Cobra Launcher";
            this.label_version.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            //
            // tabPage_config_profiles
            // 
            this.tabPage_config_profiles.Controls.Add(this.button_config_profiles_down);
            this.tabPage_config_profiles.Controls.Add(this.button_config_profiles_up);
            this.tabPage_config_profiles.Controls.Add(this.button_config_profiles_clone);
            this.tabPage_config_profiles.Controls.Add(this.button_config_profiles_edit);
            this.tabPage_config_profiles.Controls.Add(this.listBox_config_profiles);
            this.tabPage_config_profiles.Controls.Add(this.button_config_profiles_add);
            this.tabPage_config_profiles.Controls.Add(this.button_config_profiles_delete);
            this.tabPage_config_profiles.Controls.Add(this.listBox_config_cmdr);
            this.tabPage_config_profiles.Controls.Add(this.button_config_cmdr_add);
            this.tabPage_config_profiles.Controls.Add(this.button_config_cmdr_delete);
            this.tabPage_config_profiles.Controls.Add(this.button_config_cmdr_login);
            this.tabPage_config_profiles.Controls.Add(this.button_config_cmdr_rename);
            this.tabPage_config_profiles.Controls.Add(label_config_profiles);
            this.tabPage_config_profiles.Controls.Add(label_config_cmdrs);
            this.tabPage_config_profiles.Location = new System.Drawing.Point(4, 22);
            this.tabPage_config_profiles.Name = "tabPage_config_profiles";
            this.tabPage_config_profiles.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage_config_profiles.Size = new System.Drawing.Size(797, 523);
            this.tabPage_config_profiles.TabIndex = 1;
            this.tabPage_config_profiles.Text = "Profiles";
            this.tabPage_config_profiles.UseVisualStyleBackColor = true;
            //
            // label_config_profiles
            //
            label_config_profiles.AutoSize = true;
            label_config_profiles.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            label_config_profiles.Location = new System.Drawing.Point(3, 6);
            label_config_profiles.Name = "label_config_profiles";
            label_config_profiles.Size = new System.Drawing.Size(82, 17);
            label_config_profiles.TabIndex = 12;
            label_config_profiles.Text = "PROFILES";
            //
            // label_config_cmdrs
            //
            label_config_cmdrs.AutoSize = true;
            label_config_cmdrs.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            label_config_cmdrs.Location = new System.Drawing.Point(506, 6);
            label_config_cmdrs.Name = "label_config_cmdrs";
            label_config_cmdrs.Size = new System.Drawing.Size(58, 17);
            label_config_cmdrs.TabIndex = 13;
            label_config_cmdrs.Text = "CMDRS";
            // 
            // button_config_profiles_edit
            // 
            this.button_config_profiles_edit.Location = new System.Drawing.Point(102, 28);
            this.button_config_profiles_edit.Name = "button_config_profiles_edit";
            this.button_config_profiles_edit.Size = new System.Drawing.Size(75, 23);
            this.button_config_profiles_edit.TabIndex = 2;
            this.button_config_profiles_edit.Text = "Edit...";
            this.button_config_profiles_edit.UseVisualStyleBackColor = true;
            this.button_config_profiles_edit.Click += new System.EventHandler(this.button_config_profiles_edit_Click);
            // 
            // button_config_profiles_clone
            // 
            this.button_config_profiles_clone.Location = new System.Drawing.Point(183, 28);
            this.button_config_profiles_clone.Name = "button_config_profiles_clone";
            this.button_config_profiles_clone.Size = new System.Drawing.Size(75, 23);
            this.button_config_profiles_clone.TabIndex = 3;
            this.button_config_profiles_clone.Text = "Clone...";
            this.button_config_profiles_clone.UseVisualStyleBackColor = true;
            this.button_config_profiles_clone.Click += new System.EventHandler(this.button_config_profiles_clone_Click);
            // 
            // button_config_profiles_up
            // 
            this.button_config_profiles_up.AccessibleName = "Move profile up";
            this.button_config_profiles_up.Location = new System.Drawing.Point(264, 28);
            this.button_config_profiles_up.Name = "button_config_profiles_up";
            this.button_config_profiles_up.Size = new System.Drawing.Size(75, 23);
            this.button_config_profiles_up.TabIndex = 4;
            this.button_config_profiles_up.Text = "Move up";
            this.button_config_profiles_up.UseVisualStyleBackColor = true;
            this.button_config_profiles_up.Click += new System.EventHandler(this.button_config_profiles_up_Click);
            // 
            // button_config_profiles_down
            // 
            this.button_config_profiles_down.AccessibleName = "Move profile down";
            this.button_config_profiles_down.Location = new System.Drawing.Point(345, 28);
            this.button_config_profiles_down.Name = "button_config_profiles_down";
            this.button_config_profiles_down.Size = new System.Drawing.Size(75, 23);
            this.button_config_profiles_down.TabIndex = 5;
            this.button_config_profiles_down.Text = "Move down";
            this.button_config_profiles_down.UseVisualStyleBackColor = true;
            this.button_config_profiles_down.Click += new System.EventHandler(this.button_config_profiles_down_Click);
            // 
            // listBox_config_profiles
            // 
            this.listBox_config_profiles.AccessibleName = "Profiles";
            this.listBox_config_profiles.FormattingEnabled = true;
            this.listBox_config_profiles.Location = new System.Drawing.Point(7, 57);
            this.listBox_config_profiles.Name = "listBox_config_profiles";
            this.listBox_config_profiles.Size = new System.Drawing.Size(490, 462);
            this.listBox_config_profiles.TabIndex = 1;
            // 
            // button_config_profiles_add
            // 
            this.button_config_profiles_add.Location = new System.Drawing.Point(6, 28);
            this.button_config_profiles_add.Name = "button_config_profiles_add";
            this.button_config_profiles_add.Size = new System.Drawing.Size(90, 23);
            this.button_config_profiles_add.TabIndex = 0;
            this.button_config_profiles_add.Text = "Add profile...";
            this.button_config_profiles_add.UseVisualStyleBackColor = true;
            this.button_config_profiles_add.Click += new System.EventHandler(this.button_config_profiles_add_Click);
            // 
            // button_config_profiles_delete
            // 
            this.button_config_profiles_delete.Location = new System.Drawing.Point(426, 28);
            this.button_config_profiles_delete.Name = "button_config_profiles_delete";
            this.button_config_profiles_delete.Size = new System.Drawing.Size(71, 23);
            this.button_config_profiles_delete.TabIndex = 6;
            this.button_config_profiles_delete.Text = "Delete";
            this.button_config_profiles_delete.UseVisualStyleBackColor = true;
            this.button_config_profiles_delete.Click += new System.EventHandler(this.button_config_profiles_delete_Click);
            // 
            // listBox_config_cmdr
            // 
            this.listBox_config_cmdr.AccessibleName = "CMDRs";
            this.listBox_config_cmdr.FormattingEnabled = true;
            this.listBox_config_cmdr.HorizontalScrollbar = true;
            this.listBox_config_cmdr.Location = new System.Drawing.Point(509, 57);
            this.listBox_config_cmdr.Name = "listBox_config_cmdr";
            this.listBox_config_cmdr.Size = new System.Drawing.Size(282, 462);
            this.listBox_config_cmdr.TabIndex = 11;
            // 
            // button_config_cmdr_add
            // 
            this.button_config_cmdr_add.Location = new System.Drawing.Point(509, 28);
            this.button_config_cmdr_add.Name = "button_config_cmdr_add";
            this.button_config_cmdr_add.Size = new System.Drawing.Size(84, 23);
            this.button_config_cmdr_add.TabIndex = 7;
            this.button_config_cmdr_add.Text = "Add CMDR...";
            this.button_config_cmdr_add.UseVisualStyleBackColor = true;
            this.button_config_cmdr_add.Click += new System.EventHandler(this.button_config_cmdr_add_Click);
            // 
            // button_config_cmdr_delete
            // 
            this.button_config_cmdr_delete.Location = new System.Drawing.Point(735, 28);
            this.button_config_cmdr_delete.Name = "button_config_cmdr_delete";
            this.button_config_cmdr_delete.Size = new System.Drawing.Size(56, 23);
            this.button_config_cmdr_delete.TabIndex = 10;
            this.button_config_cmdr_delete.Text = "Delete";
            this.button_config_cmdr_delete.UseVisualStyleBackColor = true;
            this.button_config_cmdr_delete.Click += new System.EventHandler(this.button_config_cmdr_delete_Click);
            // 
            // button_config_cmdr_login
            // 
            this.button_config_cmdr_login.Location = new System.Drawing.Point(673, 28);
            this.button_config_cmdr_login.Name = "button_config_cmdr_login";
            this.button_config_cmdr_login.Size = new System.Drawing.Size(56, 23);
            this.button_config_cmdr_login.TabIndex = 9;
            this.button_config_cmdr_login.Text = "Log in...";
            this.button_config_cmdr_login.UseVisualStyleBackColor = true;
            this.button_config_cmdr_login.Click += new System.EventHandler(this.button_config_cmdr_login_Click);
            // 
            // button_config_cmdr_rename
            // 
            this.button_config_cmdr_rename.Location = new System.Drawing.Point(599, 28);
            this.button_config_cmdr_rename.Name = "button_config_cmdr_rename";
            this.button_config_cmdr_rename.Size = new System.Drawing.Size(68, 23);
            this.button_config_cmdr_rename.TabIndex = 8;
            this.button_config_cmdr_rename.Text = "Rename...";
            this.button_config_cmdr_rename.UseVisualStyleBackColor = true;
            this.button_config_cmdr_rename.Click += new System.EventHandler(this.button_config_cmdr_rename_Click);
            // 
            // tabPage_config_bindings
            // 
            this.tabPage_config_bindings.Location = new System.Drawing.Point(4, 22);
            this.tabPage_config_bindings.Name = "tabPage_config_bindings";
            this.tabPage_config_bindings.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage_config_bindings.Size = new System.Drawing.Size(797, 523);
            this.tabPage_config_bindings.TabIndex = 3;
            this.tabPage_config_bindings.Text = "Bindings";
            this.tabPage_config_bindings.UseVisualStyleBackColor = true;
            // 
            // tabPage_config_graphics
            // 
            this.tabPage_config_graphics.Location = new System.Drawing.Point(4, 22);
            this.tabPage_config_graphics.Name = "tabPage_config_graphics";
            this.tabPage_config_graphics.Padding = new System.Windows.Forms.Padding(3);
            this.tabPage_config_graphics.Size = new System.Drawing.Size(797, 523);
            this.tabPage_config_graphics.TabIndex = 4;
            this.tabPage_config_graphics.Text = "Graphics";
            this.tabPage_config_graphics.UseVisualStyleBackColor = true;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.ClientSize = new System.Drawing.Size(819, 754);
            this.Controls.Add(this.splitContainer1);
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.Name = "MainForm";
            this.Text = "Cobra Launcher – Elite Dangerous";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.Load += new System.EventHandler(this.MainForm_Load);
            groupBox_conf_general_gui.ResumeLayout(false);
            groupBox_conf_general_gui.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDown_conf_general_gui_launch_delay)).EndInit();
            groupBox_conf_general_launcher.ResumeLayout(false);
            groupBox_conf_general_launcher.PerformLayout();
            this.splitContainer1.Panel1.ResumeLayout(false);
            this.splitContainer1.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.splitContainer1)).EndInit();
            this.splitContainer1.ResumeLayout(false);
            this.tabControl1.ResumeLayout(false);
            this.tabPage_console.ResumeLayout(false);
            this.tabPage_config.ResumeLayout(false);
            this.tabControl_config.ResumeLayout(false);
            this.tabPage_config_general.ResumeLayout(false);
            this.tabPage_config_profiles.ResumeLayout(false);
            this.tabPage_config_bindings.ResumeLayout(false);
            this.tabPage_config_graphics.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion
        private ed_min_launcher_gui.LaunchPanel launchPanel;
        private System.Windows.Forms.RichTextBox richTextBox_console;
        private System.Windows.Forms.SplitContainer splitContainer1;
        private System.Windows.Forms.TabControl tabControl1;
        private System.Windows.Forms.TabPage tabPage_console;
        private System.Windows.Forms.TabPage tabPage_config;
        private System.Windows.Forms.TabControl tabControl_config;
        private System.Windows.Forms.TabPage tabPage_config_general;
        private System.Windows.Forms.TabPage tabPage_config_profiles;
        private System.Windows.Forms.Button button_config_cmdr_delete;
        private System.Windows.Forms.Button button_config_cmdr_add;
        private System.Windows.Forms.Button button_config_cmdr_login;
        private System.Windows.Forms.Button button_config_cmdr_rename;
        private System.Windows.Forms.ListBox listBox_config_cmdr;
        private System.Windows.Forms.TabPage tabPage_config_bindings;
        private System.Windows.Forms.TabPage tabPage_config_graphics;
        private System.Windows.Forms.CheckBox checkBox_conf_general_gui_autolaunch;
        private System.Windows.Forms.CheckBox checkBox_conf_general_gui_autoclose;
        private System.Windows.Forms.ComboBox comboBox_conf_general_gui_color_mode;
        private System.Windows.Forms.CheckBox checkBox_conf_general_gui_hide_tokens;
        private System.Windows.Forms.CheckBox checkBox_conf_general_gui_log_to_file;
        private System.Windows.Forms.Button button_conf_general_gui_open_logs;
        private System.Windows.Forms.ListBox listBox_config_profiles;
        private System.Windows.Forms.Button button_config_profiles_add;
        private System.Windows.Forms.Button button_config_profiles_delete;
        private System.Windows.Forms.Button button_config_profiles_edit;
        private System.Windows.Forms.Button button_config_profiles_clone;
        private System.Windows.Forms.Button button_config_profiles_up;
        private System.Windows.Forms.Button button_config_profiles_down;
        private System.Windows.Forms.Button button_open_config;
        private System.Windows.Forms.Button button_open_secondary;
        private System.Windows.Forms.Label label_open_secondary;
        private System.Windows.Forms.Label label_version;
        private System.Windows.Forms.CheckBox checkBox_conf_general_launcher_dryrun;
        private System.Windows.Forms.TextBox textBox_conf_general_launcher_exe;
        private System.Windows.Forms.NumericUpDown numericUpDown_conf_general_gui_launch_delay;
        private System.Windows.Forms.Button button_open_gamedir;
        private System.Windows.Forms.Button button_browse_gamedir;
        private System.Windows.Forms.TextBox textBox_conf_general_game_dir;
        private System.Windows.Forms.Label label_gamedir;
        private System.Windows.Forms.Button button_download_minlauncher;
        private System.Windows.Forms.ComboBox comboBox_minlauncher_version;
        private System.Windows.Forms.Button button_refresh_versions;
        private System.Windows.Forms.Label label_minlauncher_installed;
    }
}

