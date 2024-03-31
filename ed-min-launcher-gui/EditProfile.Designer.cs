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
            System.Windows.Forms.GroupBox groupBox_lauch_options;
            this.textBox_name = new System.Windows.Forms.TextBox();
            this.comboBox_cmdr = new System.Windows.Forms.ComboBox();
            this.label1 = new System.Windows.Forms.Label();
            this.comboBox_game = new System.Windows.Forms.ComboBox();
            this.checkBox_vr = new System.Windows.Forms.CheckBox();
            this.button_save = new System.Windows.Forms.Button();
            label_name = new System.Windows.Forms.Label();
            label_cmdr = new System.Windows.Forms.Label();
            groupBox_general = new System.Windows.Forms.GroupBox();
            groupBox_lauch_options = new System.Windows.Forms.GroupBox();
            groupBox_general.SuspendLayout();
            groupBox_lauch_options.SuspendLayout();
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
            label_cmdr.Size = new System.Drawing.Size(39, 13);
            label_cmdr.TabIndex = 3;
            label_cmdr.Text = "CMDR";
            label_cmdr.Click += new System.EventHandler(this.label_cmdr_Click);
            // 
            // textBox_name
            // 
            this.textBox_name.Location = new System.Drawing.Point(77, 19);
            this.textBox_name.Name = "textBox_name";
            this.textBox_name.Size = new System.Drawing.Size(512, 20);
            this.textBox_name.TabIndex = 1;
            this.textBox_name.TextChanged += new System.EventHandler(this.textBox1_TextChanged);
            // 
            // comboBox_cmdr
            // 
            this.comboBox_cmdr.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_cmdr.FormattingEnabled = true;
            this.comboBox_cmdr.Items.AddRange(new object[] {
            "a",
            "b",
            "c"});
            this.comboBox_cmdr.Location = new System.Drawing.Point(77, 45);
            this.comboBox_cmdr.Name = "comboBox_cmdr";
            this.comboBox_cmdr.Size = new System.Drawing.Size(512, 21);
            this.comboBox_cmdr.TabIndex = 2;
            // 
            // groupBox_general
            // 
            groupBox_general.Controls.Add(label_cmdr);
            groupBox_general.Controls.Add(this.textBox_name);
            groupBox_general.Controls.Add(this.label1);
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
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(6, 75);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(35, 13);
            this.label1.TabIndex = 5;
            this.label1.Text = "Game";
            // 
            // comboBox_game
            // 
            this.comboBox_game.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.comboBox_game.FormattingEnabled = true;
            this.comboBox_game.Items.AddRange(new object[] {
            "Odyssey",
            "Horizons",
            "Legacy"});
            this.comboBox_game.Location = new System.Drawing.Point(77, 72);
            this.comboBox_game.Name = "comboBox_game";
            this.comboBox_game.Size = new System.Drawing.Size(512, 21);
            this.comboBox_game.TabIndex = 4;
            // 
            // groupBox_lauch_options
            // 
            groupBox_lauch_options.Controls.Add(this.checkBox_vr);
            groupBox_lauch_options.Location = new System.Drawing.Point(12, 118);
            groupBox_lauch_options.Name = "groupBox_lauch_options";
            groupBox_lauch_options.Size = new System.Drawing.Size(595, 100);
            groupBox_lauch_options.TabIndex = 5;
            groupBox_lauch_options.TabStop = false;
            groupBox_lauch_options.Text = "Launch options";
            // 
            // checkBox_vr
            // 
            this.checkBox_vr.AutoSize = true;
            this.checkBox_vr.Location = new System.Drawing.Point(6, 19);
            this.checkBox_vr.Name = "checkBox_vr";
            this.checkBox_vr.Size = new System.Drawing.Size(71, 17);
            this.checkBox_vr.TabIndex = 0;
            this.checkBox_vr.Text = "VR Mode";
            this.checkBox_vr.UseVisualStyleBackColor = true;
            // 
            // button_save
            // 
            this.button_save.Location = new System.Drawing.Point(532, 224);
            this.button_save.Name = "button_save";
            this.button_save.Size = new System.Drawing.Size(75, 23);
            this.button_save.TabIndex = 6;
            this.button_save.Text = "Save";
            this.button_save.UseVisualStyleBackColor = true;
            this.button_save.Click += new System.EventHandler(this.button_save_Click);
            // 
            // EditProfile
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 13F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(619, 256);
            this.Controls.Add(this.button_save);
            this.Controls.Add(groupBox_lauch_options);
            this.Controls.Add(groupBox_general);
            this.Name = "EditProfile";
            this.Text = "Profile editor";
            this.Load += new System.EventHandler(this.EditProfile_Load);
            groupBox_general.ResumeLayout(false);
            groupBox_general.PerformLayout();
            groupBox_lauch_options.ResumeLayout(false);
            groupBox_lauch_options.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion

        private System.Windows.Forms.TextBox textBox_name;
        private System.Windows.Forms.ComboBox comboBox_cmdr;
        private System.Windows.Forms.CheckBox checkBox_vr;
        private System.Windows.Forms.Button button_save;
        private System.Windows.Forms.ComboBox comboBox_game;
        private System.Windows.Forms.Label label1;
    }
}