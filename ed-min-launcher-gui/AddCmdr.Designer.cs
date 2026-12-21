namespace ed_min_launcher_gui
{
    partial class AddCmdr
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
            System.Windows.Forms.Label label_cmdr;
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddCmdr));
            this.textBox_cmdr_alias = new System.Windows.Forms.TextBox();
            this.textBox_cmdr_username = new System.Windows.Forms.TextBox();
            this.label_alias = new System.Windows.Forms.Label();
            this.label_alias_help = new System.Windows.Forms.Label();
            this.button_add_cmdr = new System.Windows.Forms.Button();
            this.button_cancel = new System.Windows.Forms.Button();
            label_cmdr = new System.Windows.Forms.Label();
            this.SuspendLayout();
            // 
            // textBox_cmdr_alias
            // 
            this.textBox_cmdr_alias.Location = new System.Drawing.Point(90, 38);
            this.textBox_cmdr_alias.Name = "textBox_cmdr_alias";
            this.textBox_cmdr_alias.Size = new System.Drawing.Size(334, 20);
            this.textBox_cmdr_alias.TabIndex = 1;
            // 
            // textBox_cmdr_username
            // 
            this.textBox_cmdr_username.Location = new System.Drawing.Point(90, 12);
            this.textBox_cmdr_username.Name = "textBox_cmdr_username";
            this.textBox_cmdr_username.Size = new System.Drawing.Size(334, 20);
            this.textBox_cmdr_username.TabIndex = 0;
            // 
            // label_alias
            // 
            this.label_alias.AutoSize = true;
            this.label_alias.Location = new System.Drawing.Point(12, 41);
            this.label_alias.Name = "label_alias";
            this.label_alias.Size = new System.Drawing.Size(29, 13);
            this.label_alias.TabIndex = 5;
            this.label_alias.Text = "Alias";
            // 
            // label_cmdr
            // 
            label_cmdr.AutoSize = true;
            label_cmdr.Location = new System.Drawing.Point(12, 15);
            label_cmdr.Name = "label_cmdr";
            label_cmdr.Size = new System.Drawing.Size(65, 13);
            label_cmdr.TabIndex = 4;
            label_cmdr.Text = "CMDR name";
            // 
            // label_alias_help
            // 
            this.label_alias_help.Location = new System.Drawing.Point(12, 65);
            this.label_alias_help.Name = "label_alias_help";
            this.label_alias_help.Size = new System.Drawing.Size(412, 32);
            this.label_alias_help.TabIndex = 6;
            this.label_alias_help.Text = "The alias is min-ed-launcher's name for this account's login, such as main or alt1 (no spaces).";
            // 
            // button_add_cmdr
            // 
            this.button_add_cmdr.Location = new System.Drawing.Point(268, 104);
            this.button_add_cmdr.Name = "button_add_cmdr";
            this.button_add_cmdr.Size = new System.Drawing.Size(75, 23);
            this.button_add_cmdr.TabIndex = 2;
            this.button_add_cmdr.Text = "Add";
            this.button_add_cmdr.UseVisualStyleBackColor = true;
            this.button_add_cmdr.Click += new System.EventHandler(this.button_add_cmdr_Click);
            // 
            // button_cancel
            // 
            this.button_cancel.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.button_cancel.Location = new System.Drawing.Point(349, 104);
            this.button_cancel.Name = "button_cancel";
            this.button_cancel.Size = new System.Drawing.Size(75, 23);
            this.button_cancel.TabIndex = 3;
            this.button_cancel.Text = "Cancel";
            this.button_cancel.UseVisualStyleBackColor = true;
            // 
            // AddCmdr
            // 
            this.AcceptButton = this.button_add_cmdr;
            this.CancelButton = this.button_cancel;
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(436, 139);
            this.Controls.Add(this.textBox_cmdr_username);
            this.Controls.Add(this.textBox_cmdr_alias);
            this.Controls.Add(this.button_add_cmdr);
            this.Controls.Add(this.button_cancel);
            this.Controls.Add(label_cmdr);
            this.Controls.Add(this.label_alias);
            this.Controls.Add(this.label_alias_help);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.Name = "AddCmdr";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Add CMDR";
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.TextBox textBox_cmdr_alias;
        private System.Windows.Forms.TextBox textBox_cmdr_username;
        private System.Windows.Forms.Label label_alias;
        private System.Windows.Forms.Label label_alias_help;
        private System.Windows.Forms.Button button_add_cmdr;
        private System.Windows.Forms.Button button_cancel;
    }
}