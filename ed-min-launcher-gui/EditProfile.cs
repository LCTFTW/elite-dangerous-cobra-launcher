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

        internal const string SteamAccountText = "Steam account";

        /// <summary>Where "Steam account" is in the CMDR dropdown: after the CMDRs.</summary>
        private readonly int steamAccountIndex;

        /// <summary>The Steam checkbox as the user set it for a CMDR, kept while "Steam account" locks it.</summary>
        private bool steamCompatibleChoice;

        /// <param name="bindingsSets">The bindings sets that exist now (<see cref="OptionSets.List"/>).</param>
        /// <param name="graphicsSets">The graphics sets that exist now.</param>
        internal EditProfile(AppStore store, IReadOnlyList<KeyValuePair<int?, string>> cmdrs, IReadOnlyList<string> bindingsSets,
            IReadOnlyList<string> graphicsSets, Profile? profile = null)
        {
            this.store = store;
            this.existing = profile;
            profile ??= new Profile();

            InitializeComponent();

            // The CMDRs, then "Steam account" (owner, 2026-12-09): without any CMDR, it's the only choice and the default.
            List<KeyValuePair<int?, string>> accounts = [.. cmdrs, new(null, SteamAccountText)];
            this.steamAccountIndex = accounts.Count - 1;
            this.comboBox_cmdr.DisplayMember = "Value";
            this.comboBox_cmdr.ValueMember = "Key";
            this.comboBox_cmdr.DataSource = accounts;
            int cmdrIndex = accounts.FindIndex(c => c.Key != null && c.Key == profile.CmdrIndex);
            if (profile.SteamAccount)
            {
                this.comboBox_cmdr.SelectedIndex = this.steamAccountIndex;
            }
            else if (profile.CmdrIndex != null && cmdrIndex >= 0)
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
            this.steamCompatibleChoice = profile.SteamCompatible && !profile.SteamAccount;
            this.comboBox_cmdr.SelectedIndexChanged += (_, _) => showSteamChoice();
            this.checkBox_steam.CheckedChanged += (_, _) =>
            {
                if (this.checkBox_steam.Enabled)
                {
                    this.steamCompatibleChoice = this.checkBox_steam.Checked;
                }
            };
            showSteamChoice();
            this.textBox_extra_args.Text = profile.ExtraArgs;
            fillSets(this.comboBox_bindings, bindingsSets, profile.BindingsSet, "Don't switch (use the game's own bindings)");
            fillSets(this.comboBox_graphics, graphicsSets, profile.GraphicsSet, "Don't switch (use the game's own graphics settings)");
            this.numericUpDown_restart_delay.Value = Math.Clamp(profile.RestartDelay,
                (int)this.numericUpDown_restart_delay.Minimum, (int)this.numericUpDown_restart_delay.Maximum);
        }

        private bool steamAccountSelected => this.comboBox_cmdr.SelectedIndex == this.steamAccountIndex;

        /// <summary>The Steam account always logs in through Steam, so the checkbox is ticked and locked for it.</summary>
        private void showSteamChoice()
        {
            bool steam = steamAccountSelected;
            this.checkBox_steam.Enabled = !steam;
            this.checkBox_steam.Checked = steam || this.steamCompatibleChoice;
        }

        /// <summary>"Don't switch" plus the sets. A set the profile names that no longer exists stays selectable, marked missing.</summary>
        private static void fillSets(ComboBox box, IReadOnlyList<string> sets, string current, string dontSwitch)
        {
            List<KeyValuePair<string, string>> items = [new("", dontSwitch)];
            items.AddRange(sets.Select(s => new KeyValuePair<string, string>(s, s)));
            if (current.Length > 0 && !sets.Contains(current, StringComparer.OrdinalIgnoreCase))
            {
                items.Add(new(current, current + " (missing)"));
            }

            box.DisplayMember = "Value";
            box.ValueMember = "Key";
            box.DataSource = items;
            box.SelectedIndex = Math.Min(Math.Max(0, items.FindIndex(i => string.Equals(i.Key, current, StringComparison.OrdinalIgnoreCase))), box.Items.Count - 1);
        }

        private void button_save_Click(object? sender, EventArgs e)
        {
            string name = this.textBox_name.Text.Trim();
            if (name.Length == 0)
            {
                MessageBox.Show("Enter a profile name.", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool steamAccount = steamAccountSelected;
            int? cmdrIndex = this.comboBox_cmdr.SelectedValue as int?;
            if (!steamAccount && cmdrIndex == null)
            {
                MessageBox.Show("Choose a CMDR or " + SteamAccountText + ".", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Profile edited = (this.existing ?? new Profile()) with
            {
                Name = name,
                CmdrIndex = steamAccount ? null : cmdrIndex,
                SteamAccount = steamAccount,
                Product = this.comboBox_game.SelectedValue as string,
                Vr = this.checkBox_vr.Checked,
                AutoRestart = this.checkBox_auto_restart.Checked,
                RestartDelay = (int)this.numericUpDown_restart_delay.Value,
                SteamCompatible = this.checkBox_steam.Checked,
                ExtraArgs = this.textBox_extra_args.Text.Trim(),
                BindingsSet = this.comboBox_bindings.SelectedValue as string ?? "",
                GraphicsSet = this.comboBox_graphics.SelectedValue as string ?? "",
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
