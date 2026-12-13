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
            System.Windows.Forms.GroupBox Details;
            System.Windows.Forms.Label label_cmdr;
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(AddCmdr));
            this.textBox_cmdr_alias = new System.Windows.Forms.TextBox();
            this.textBox_cmdr_username = new System.Windows.Forms.TextBox();
            this.label_alias = new System.Windows.Forms.Label();
            this.button_add_cmdr = new System.Windows.Forms.Button();
            Details = new System.Windows.Forms.GroupBox();
            label_cmdr = new System.Windows.Forms.Label();
            Details.SuspendLayout();
            this.SuspendLayout();
            // 
            // Details
            // 
            Details.Controls.Add(this.textBox_cmdr_alias);
            Details.Controls.Add(this.textBox_cmdr_username);
            Details.Controls.Add(this.label_alias);
            Details.Controls.Add(label_cmdr);
            Details.Location = new System.Drawing.Point(12, 12);
            Details.Name = "Details";
            Details.Size = new System.Drawing.Size(412, 97);
            Details.TabIndex = 0;
            Details.TabStop = false;
            Details.Text = "Details";
            // 
            // textBox_cmdr_alias
            // 
            this.textBox_cmdr_alias.Location = new System.Drawing.Point(52, 57);
            this.textBox_cmdr_alias.Name = "textBox_cmdr_alias";
            this.textBox_cmdr_alias.Size = new System.Drawing.Size(354, 20);
            this.textBox_cmdr_alias.TabIndex = 3;
            // 
            // textBox_cmdr_username
            // 
            this.textBox_cmdr_username.Location = new System.Drawing.Point(51, 31);
            this.textBox_cmdr_username.Name = "textBox_cmdr_username";
            this.textBox_cmdr_username.Size = new System.Drawing.Size(355, 20);
            this.textBox_cmdr_username.TabIndex = 2;
            // 
            // label_alias
            // 
            this.label_alias.AutoSize = true;
            this.label_alias.Location = new System.Drawing.Point(8, 65);
            this.label_alias.Name = "label_alias";
            this.label_alias.Size = new System.Drawing.Size(37, 13);
            this.label_alias.TabIndex = 1;
            this.label_alias.Text = "ALIAS";
            // 
            // label_cmdr
            // 
            label_cmdr.AutoSize = true;
            label_cmdr.Location = new System.Drawing.Point(6, 34);
            label_cmdr.Name = "label_cmdr";
            label_cmdr.Size = new System.Drawing.Size(39, 13);
            label_cmdr.TabIndex = 0;
            label_cmdr.Text = "CMDR";
            // 
            // button_add_cmdr
            // 
            this.button_add_cmdr.Location = new System.Drawing.Point(12, 115);
            this.button_add_cmdr.Name = "button_add_cmdr";
            this.button_add_cmdr.Size = new System.Drawing.Size(406, 23);
            this.button_add_cmdr.TabIndex = 1;
            this.button_add_cmdr.Text = "ADD";
            this.button_add_cmdr.UseVisualStyleBackColor = true;
            this.button_add_cmdr.Click += new System.EventHandler(this.button_add_cmdr_Click);
            // 
            // AddCmdr
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(436, 150);
            this.Controls.Add(this.button_add_cmdr);
            this.Controls.Add(Details);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.FixedSingle;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.MaximizeBox = false;
            this.Name = "AddCmdr";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Add CMDR";
            Details.ResumeLayout(false);
            Details.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TextBox textBox_cmdr_alias;
        private System.Windows.Forms.TextBox textBox_cmdr_username;
        private System.Windows.Forms.Label label_alias;
        private System.Windows.Forms.Button button_add_cmdr;
    }
}