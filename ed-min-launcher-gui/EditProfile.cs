namespace ed_min_launcher_gui
{
    public partial class EditProfile : Form
    {
        private static readonly KeyValuePair<string, string>[] Products =
        [
            new("edo", "Odyssey"),
            new("edh4", "Horizons"),
            new("edh", "Horizons (legacy)"),
        ];

        private readonly AppStore store;

        // null when adding a new profile.
        private readonly Profile? existing;

        internal EditProfile(AppStore store, IReadOnlyList<KeyValuePair<int?, string>> cmdrs, Profile? profile = null)
        {
            this.store = store;
            this.existing = profile;
            profile ??= new Profile();

            InitializeComponent();

            this.comboBox_cmdr.DisplayMember = "Value";
            this.comboBox_cmdr.ValueMember = "Key";
            this.comboBox_cmdr.DataSource = cmdrs.ToList();
            int cmdrIndex = cmdrs.ToList().FindIndex(c => c.Key == profile.CmdrIndex);
            if (profile.CmdrIndex != null && cmdrIndex >= 0)
            {
                this.comboBox_cmdr.SelectedIndex = cmdrIndex;
            }
            else if (this.existing != null)
            {
                // The profile's CMDR is gone: make the user pick one rather than silently using the first.
                this.comboBox_cmdr.SelectedIndex = -1;
            }

            this.textBox_name.Text = profile.Name;

            this.comboBox_game.DisplayMember = "Value";
            this.comboBox_game.ValueMember = "Key";
            this.comboBox_game.DataSource = Products.ToList();
            int productIndex = Array.FindIndex(Products, p => p.Key == profile.Product);
            if (productIndex >= 0)
            {
                this.comboBox_game.SelectedIndex = productIndex;
            }
            else if (this.existing != null)
            {
                // No product (or an unknown one): keep it empty so Save writes null back instead of "edo".
                this.comboBox_game.SelectedIndex = -1;
            }

            this.checkBox_vr.Checked = profile.Vr;
            this.checkBox_auto_restart.Checked = profile.AutoRestart;
            this.checkBox_steam.Checked = profile.SteamCompatible;
            this.textBox_extra_args.Text = profile.ExtraArgs;
            this.numericUpDown_restart_delay.Value = Math.Clamp(profile.RestartDelay,
                (int)this.numericUpDown_restart_delay.Minimum, (int)this.numericUpDown_restart_delay.Maximum);
        }

        private void button_save_Click(object? sender, EventArgs e)
        {
            string name = this.textBox_name.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("Enter a profile name.", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (this.comboBox_cmdr.SelectedValue is not int cmdrIndex)
            {
                MessageBox.Show("Choose a CMDR (add one on the CMDRs tab first).", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Profile edited = (this.existing ?? new Profile()) with
            {
                Name = name,
                CmdrIndex = cmdrIndex,
                Product = this.comboBox_game.SelectedValue as string,
                Vr = this.checkBox_vr.Checked,
                AutoRestart = this.checkBox_auto_restart.Checked,
                RestartDelay = (int)this.numericUpDown_restart_delay.Value,
                SteamCompatible = this.checkBox_steam.Checked,
                ExtraArgs = this.textBox_extra_args.Text.Trim(),
            };

            if (this.existing == null)
            {
                this.store.AddProfile(edited);
            }
            else
            {
                this.store.UpdateProfile(edited);
            }

            this.Close();
        }
    }
}
