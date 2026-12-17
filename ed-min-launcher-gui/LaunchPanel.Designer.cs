namespace ed_min_launcher_gui
{
    partial class LaunchPanel
    {
        /// <summary>Required designer variable.</summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>Clean up any resources being used.</summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Component Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.Windows.Forms.Label label_cmdr;
            System.Windows.Forms.Label label_profile;
            System.Windows.Forms.Label label_summary_title;
            this.listBox_cmdrs = new System.Windows.Forms.ListBox();
            this.listBox_profiles = new System.Windows.Forms.ListBox();
            this.button_edit = new System.Windows.Forms.Button();
            this.label_summary = new System.Windows.Forms.Label();
            this.label_server_status = new System.Windows.Forms.Label();
            this.button_launch = new System.Windows.Forms.Button();
            label_cmdr = new System.Windows.Forms.Label();
            label_profile = new System.Windows.Forms.Label();
            label_summary_title = new System.Windows.Forms.Label();
            this.SuspendLayout();
            //
            // label_cmdr
            //
            label_cmdr.AutoSize = true;
            label_cmdr.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            label_cmdr.Location = new System.Drawing.Point(3, 6);
            label_cmdr.Name = "label_cmdr";
            label_cmdr.Size = new System.Drawing.Size(50, 17);
            label_cmdr.TabIndex = 4;
            label_cmdr.Text = "CMDR";
            //
            // listBox_cmdrs
            //
            this.listBox_cmdrs.FormattingEnabled = true;
            this.listBox_cmdrs.Location = new System.Drawing.Point(6, 26);
            this.listBox_cmdrs.Name = "listBox_cmdrs";
            this.listBox_cmdrs.Size = new System.Drawing.Size(258, 82);
            this.listBox_cmdrs.TabIndex = 0;
            //
            // label_profile
            //
            label_profile.AutoSize = true;
            label_profile.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            label_profile.Location = new System.Drawing.Point(269, 6);
            label_profile.Name = "label_profile";
            label_profile.Size = new System.Drawing.Size(73, 17);
            label_profile.TabIndex = 5;
            label_profile.Text = "PROFILE";
            //
            // listBox_profiles
            //
            this.listBox_profiles.FormattingEnabled = true;
            this.listBox_profiles.Location = new System.Drawing.Point(272, 26);
            this.listBox_profiles.Name = "listBox_profiles";
            this.listBox_profiles.Size = new System.Drawing.Size(262, 82);
            this.listBox_profiles.TabIndex = 1;
            //
            // button_edit
            //
            this.button_edit.Location = new System.Drawing.Point(474, 2);
            this.button_edit.Name = "button_edit";
            this.button_edit.Size = new System.Drawing.Size(60, 22);
            this.button_edit.TabIndex = 3;
            this.button_edit.Text = "Edit…";
            this.button_edit.UseVisualStyleBackColor = true;
            //
            // label_summary_title
            //
            label_summary_title.AutoSize = true;
            label_summary_title.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            label_summary_title.Location = new System.Drawing.Point(543, 9);
            label_summary_title.Name = "label_summary_title";
            label_summary_title.Size = new System.Drawing.Size(97, 13);
            label_summary_title.TabIndex = 6;
            label_summary_title.Text = "Launch summary";
            //
            // label_summary
            //
            this.label_summary.Location = new System.Drawing.Point(543, 26);
            this.label_summary.Name = "label_summary";
            this.label_summary.Size = new System.Drawing.Size(270, 56);
            this.label_summary.TabIndex = 7;
            this.label_summary.UseMnemonic = false;
            //
            // label_server_status
            //
            this.label_server_status.AutoSize = true;
            this.label_server_status.Font = new System.Drawing.Font("Microsoft Sans Serif", 10F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label_server_status.Location = new System.Drawing.Point(541, 89);
            this.label_server_status.Name = "label_server_status";
            this.label_server_status.Size = new System.Drawing.Size(226, 17);
            this.label_server_status.TabIndex = 8;
            this.label_server_status.Text = "SERVER STATUS: UNKNOWN";
            //
            // button_launch
            //
            this.button_launch.AutoEllipsis = true;
            this.button_launch.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.button_launch.Location = new System.Drawing.Point(7, 116);
            this.button_launch.Name = "button_launch";
            this.button_launch.Size = new System.Drawing.Size(800, 45);
            this.button_launch.TabIndex = 2;
            this.button_launch.Text = "LAUNCH";
            this.button_launch.UseMnemonic = false;
            this.button_launch.UseVisualStyleBackColor = true;
            //
            // LaunchPanel
            //
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Inherit;
            this.Controls.Add(label_cmdr);
            this.Controls.Add(this.listBox_cmdrs);
            this.Controls.Add(label_profile);
            this.Controls.Add(this.button_edit);
            this.Controls.Add(this.listBox_profiles);
            this.Controls.Add(label_summary_title);
            this.Controls.Add(this.label_summary);
            this.Controls.Add(this.label_server_status);
            this.Controls.Add(this.button_launch);
            this.Name = "LaunchPanel";
            this.Size = new System.Drawing.Size(819, 169);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.ListBox listBox_cmdrs;
        private System.Windows.Forms.ListBox listBox_profiles;
        private System.Windows.Forms.Button button_edit;
        private System.Windows.Forms.Label label_summary;
        private System.Windows.Forms.Label label_server_status;
        private System.Windows.Forms.Button button_launch;
    }
}
