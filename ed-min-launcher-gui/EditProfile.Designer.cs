namespace ed_min_launcher_gui
{
    partial class EditProfile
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
            System.Windows.Forms.Label label_name;
            System.Windows.Forms.Label label_cmdr;
            System.Windows.Forms.GroupBox groupBox_general;
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(EditProfile));
            this.textBox_name = new System.Windows.Forms.TextBox();
            this.label_game = new System.Windows.Forms.Label();
            this.comboBox_cmdr = new System.Windows.Forms.ComboBox();
            this.comboBox_game = new System.Windows.Forms.ComboBox();
            this.checkBox_vr = new System.Windows.Forms.CheckBox();
            this.button_save = new System.Windows.Forms.Button();
            this.button_cancel = new System.Windows.Forms.Button();
            this.checkBox_auto_restart = new System.Windows.Forms.CheckBox();
            this.numericUpDown_restart_delay = new System.Windows.Forms.NumericUpDown();
            this.label_restart_delay = new System.Windows.Forms.Label();
            this.label_extra_args = new System.Windows.Forms.Label();
            this.textBox_extra_args = new System.Windows.Forms.TextBox();
            this.label_bindings = new System.Windows.Forms.Label();
            this.comboBox_bindings = new System.Windows.Forms.ComboBox();
            this.label_graphics = new System.Windows.Forms.Label();
            this.comboBox_graphics = new System.Windows.Forms.ComboBox();
            label_name = new System.Windows.Forms.Label();
            label_cmdr = new System.Windows.Forms.Label();
            groupBox_general = new System.Windows.Forms.GroupBox();
            this.groupBox_launch_options = new System.Windows.Forms.GroupBox();
            groupBox_general.SuspendLayout();
            this.groupBox_launch_options.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDown_restart_delay)).BeginInit();
            this.SuspendLayout();
            // 
            // label_name
            // 
            label_name.AutoSize = true;
            label_name.Location = new System.Drawing.Point(6, 22);
            label_name.Name = "label_name";
            label_name.Size = new System.Drawing.Size(35, 13);
            label_name.TabIndex = 0;
            label_name.Text = "Name";
            // 
            // label_cmdr
            // 
            label_cmdr.AutoSize = true;
            label_cmdr.Location = new System.Drawing.Point(6, 48);
            label_cmdr.Name = "label_cmdr";
            label_cmdr.Size = new System.Drawing.Size(80, 13);
            label_cmdr.TabIndex = 3;
            label_cmdr.Text = "Preferred CMDR";
            // 
            // groupBox_general
            // 
            groupBox_general.Controls.Add(label_cmdr);
            groupBox_general.Controls.Add(this.textBox_name);
            groupBox_general.Controls.Add(this.label_game);
            groupBox_general.Controls.Add(this.comboBox_cmdr);
            groupBox_general.Controls.Add(this.comboBox_game);
            groupBox_general.Controls.Add(label_name);
            groupBox_general.Location = new System.Drawing.Point(12, 12);
            groupBox_general.Name = "groupBox_general";
            groupBox_general.Size = new System.Drawing.Size(595, 100);
            groupBox_general.TabIndex = 4;
            groupBox_general.TabStop = false;
            groupBox_general.Text = "General";
            // 
            // textBox_name
            // 
            this.textBox_name.Location = new System.Drawing.Point(97, 19);
            this.textBox_name.Name = "textBox_name";
            this.textBox_name.Size = new System.Drawing.Size(492, 20);
            this.textBox_name.TabIndex = 1;
            // 
            // label_game
            // 
            this.label_game.AutoSize = true;
            this.label_game.Location = new System.Drawing.Point(6, 75);
            this.label_game.Name = "label_game";
            this.label_game.Size = new System.Drawing.Size(35, 13);
            this.label_game.TabIndex = 5;
            this.label_game.Text = "Game";
            // 
            // comboBox_cmdr
            // 
            this.comboBox_cmdr.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_cmdr.FormattingEnabled = true;
            this.comboBox_cmdr.Items.AddRange(new object[] {
            "a",
            "b",
            "c"});
            this.comboBox_cmdr.Location = new System.Drawing.Point(97, 45);
            this.comboBox_cmdr.Name = "comboBox_cmdr";
            this.comboBox_cmdr.Size = new System.Drawing.Size(492, 21);
            this.comboBox_cmdr.TabIndex = 2;
            // 
            // comboBox_game
            // 
            this.comboBox_game.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_game.FormattingEnabled = true;
            this.comboBox_game.Items.AddRange(new object[] {
            "Odyssey",
            "Horizons",
            "Legacy"});
            this.comboBox_game.Location = new System.Drawing.Point(97, 72);
            this.comboBox_game.Name = "comboBox_game";
            this.comboBox_game.Size = new System.Drawing.Size(492, 21);
            this.comboBox_game.TabIndex = 4;
            // 
            // groupBox_launch_options
            // 
            this.groupBox_launch_options.Controls.Add(this.comboBox_graphics);
            this.groupBox_launch_options.Controls.Add(this.label_graphics);
            this.groupBox_launch_options.Controls.Add(this.comboBox_bindings);
            this.groupBox_launch_options.Controls.Add(this.label_bindings);
            this.groupBox_launch_options.Controls.Add(this.textBox_extra_args);
            this.groupBox_launch_options.Controls.Add(this.label_extra_args);
            this.groupBox_launch_options.Controls.Add(this.label_restart_delay);
            this.groupBox_launch_options.Controls.Add(this.numericUpDown_restart_delay);
            this.groupBox_launch_options.Controls.Add(this.checkBox_auto_restart);
            this.groupBox_launch_options.Controls.Add(this.checkBox_vr);
            this.groupBox_launch_options.Location = new System.Drawing.Point(12, 118);
            this.groupBox_launch_options.Name = "groupBox_launch_options";
            this.groupBox_launch_options.Size = new System.Drawing.Size(595, 179);
            this.groupBox_launch_options.TabIndex = 5;
            this.groupBox_launch_options.TabStop = false;
            this.groupBox_launch_options.Text = "Launch options";
            // 
            // checkBox_vr
            // 
            this.checkBox_vr.AutoSize = true;
            this.checkBox_vr.Location = new System.Drawing.Point(6, 19);
            this.checkBox_vr.Name = "checkBox_vr";
            this.checkBox_vr.Size = new System.Drawing.Size(71, 17);
            this.checkBox_vr.TabIndex = 0;
            this.checkBox_vr.Text = "VR mode";
            this.checkBox_vr.UseVisualStyleBackColor = true;
            // 
            // button_save
            // 
            this.button_save.Location = new System.Drawing.Point(451, 303);
            this.button_save.Name = "button_save";
            this.button_save.Size = new System.Drawing.Size(75, 23);
            this.button_save.TabIndex = 6;
            this.button_save.Text = "Save";
            this.button_save.UseVisualStyleBackColor = true;
            this.button_save.Click += new System.EventHandler(this.button_save_Click);
            // 
            // button_cancel
            // 
            this.button_cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.button_cancel.Location = new System.Drawing.Point(532, 303);
            this.button_cancel.Name = "button_cancel";
            this.button_cancel.Size = new System.Drawing.Size(75, 23);
            this.button_cancel.TabIndex = 7;
            this.button_cancel.Text = "Cancel";
            this.button_cancel.UseVisualStyleBackColor = true;
            // 
            // checkBox_auto_restart
            // 
            this.checkBox_auto_restart.AutoSize = true;
            this.checkBox_auto_restart.Location = new System.Drawing.Point(6, 42);
            this.checkBox_auto_restart.Name = "checkBox_auto_restart";
            this.checkBox_auto_restart.Size = new System.Drawing.Size(149, 17);
            this.checkBox_auto_restart.TabIndex = 1;
            this.checkBox_auto_restart.Text = "Restart the game whenever it closes (cancel in the countdown)";
            this.checkBox_auto_restart.UseVisualStyleBackColor = true;
            // 
            // numericUpDown_restart_delay
            // 
            this.numericUpDown_restart_delay.Location = new System.Drawing.Point(6, 65);
            this.numericUpDown_restart_delay.Name = "numericUpDown_restart_delay";
            this.numericUpDown_restart_delay.Size = new System.Drawing.Size(47, 20);
            this.numericUpDown_restart_delay.TabIndex = 2;
            // 
            // label_restart_delay
            // 
            this.label_restart_delay.AutoSize = true;
            this.label_restart_delay.Location = new System.Drawing.Point(59, 67);
            this.label_restart_delay.Name = "label_restart_delay";
            this.label_restart_delay.Size = new System.Drawing.Size(118, 13);
            this.label_restart_delay.TabIndex = 3;
            this.label_restart_delay.Text = "Restart delay (seconds)";
            //
            // label_extra_args
            //
            this.label_extra_args.AutoSize = true;
            this.label_extra_args.Location = new System.Drawing.Point(6, 97);
            this.label_extra_args.Name = "label_extra_args";
            this.label_extra_args.Size = new System.Drawing.Size(85, 13);
            this.label_extra_args.TabIndex = 5;
            this.label_extra_args.Text = "Extra arguments";
            //
            // textBox_extra_args
            //
            this.textBox_extra_args.Location = new System.Drawing.Point(97, 94);
            this.textBox_extra_args.Name = "textBox_extra_args";
            this.textBox_extra_args.Size = new System.Drawing.Size(492, 20);
            this.textBox_extra_args.TabIndex = 6;
            //
            // label_bindings
            //
            this.label_bindings.AutoSize = true;
            this.label_bindings.Location = new System.Drawing.Point(6, 124);
            this.label_bindings.Name = "label_bindings";
            this.label_bindings.Size = new System.Drawing.Size(47, 13);
            this.label_bindings.TabIndex = 7;
            this.label_bindings.Text = "Bindings";
            //
            // comboBox_bindings
            //
            this.comboBox_bindings.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_bindings.FormattingEnabled = true;
            this.comboBox_bindings.Location = new System.Drawing.Point(97, 121);
            this.comboBox_bindings.Name = "comboBox_bindings";
            this.comboBox_bindings.Size = new System.Drawing.Size(492, 21);
            this.comboBox_bindings.TabIndex = 8;
            // 
            // label_graphics
            // 
            this.label_graphics.AutoSize = true;
            this.label_graphics.Location = new System.Drawing.Point(6, 151);
            this.label_graphics.Name = "label_graphics";
            this.label_graphics.Size = new System.Drawing.Size(49, 13);
            this.label_graphics.TabIndex = 9;
            this.label_graphics.Text = "Graphics";
            // 
            // comboBox_graphics
            // 
            this.comboBox_graphics.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_graphics.FormattingEnabled = true;
            this.comboBox_graphics.Location = new System.Drawing.Point(97, 148);
            this.comboBox_graphics.Name = "comboBox_graphics";
            this.comboBox_graphics.Size = new System.Drawing.Size(492, 21);
            this.comboBox_graphics.TabIndex = 10;
            //
            // EditProfile
            //
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(619, 335);
            this.AcceptButton = this.button_save;
            this.CancelButton = this.button_cancel;
            this.Controls.Add(this.button_save);
            this.Controls.Add(this.button_cancel);
            this.Controls.Add(this.groupBox_launch_options);
            this.Controls.Add(groupBox_general);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.Name = "EditProfile";
            this.SizeGripStyle = System.Windows.Forms.SizeGripStyle.Hide;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Add profile";
            groupBox_general.ResumeLayout(false);
            groupBox_general.PerformLayout();
            this.groupBox_launch_options.ResumeLayout(false);
            this.groupBox_launch_options.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDown_restart_delay)).EndInit();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TextBox textBox_name;
        private System.Windows.Forms.ComboBox comboBox_cmdr;
        private System.Windows.Forms.CheckBox checkBox_vr;
        private System.Windows.Forms.Button button_save;
        private System.Windows.Forms.Button button_cancel;
        private System.Windows.Forms.ComboBox comboBox_game;
        private System.Windows.Forms.Label label_game;
        private System.Windows.Forms.Label label_restart_delay;
        private System.Windows.Forms.NumericUpDown numericUpDown_restart_delay;
        private System.Windows.Forms.CheckBox checkBox_auto_restart;
        private System.Windows.Forms.Label label_extra_args;
        private System.Windows.Forms.TextBox textBox_extra_args;
        private System.Windows.Forms.Label label_bindings;
        private System.Windows.Forms.ComboBox comboBox_bindings;
        private System.Windows.Forms.Label label_graphics;
        private System.Windows.Forms.ComboBox comboBox_graphics;
        private System.Windows.Forms.GroupBox groupBox_launch_options;
    }
}