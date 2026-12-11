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

        /// <summary>The profile being edited; null when adding a new profile or a clone.</summary>
        private readonly Profile? existing;

        /// <summary>The profile the form starts from: the edited one, or the original of a clone. Null for a new profile.</summary>
        private readonly Profile? source;

        /// <summary>The original of a clone, which the copy is added after; else null.</summary>
        private readonly Profile? cloneOf;

        internal const string SteamAccountText = "Steam account";

        /// <summary>Where "Steam account" is in the CMDR dropdown: after the CMDRs.</summary>
        private readonly int steamAccountIndex;

        /// <summary>The Steam checkbox as the user set it for a CMDR, kept while "Steam account" locks it.</summary>
        private bool steamCompatibleChoice;

        // v0.6 "Companion apps" group, built in code below the designer's groups.
        private const int CompanionGroupHeight = 145;
        /// <summary>The designer width of the General and Launch options groups (595 at 100%).</summary>
        private const int DesignedGroupWidth = 595;
        private readonly CheckBox checkBox_companions = new() { Text = "Start companion apps", Location = new Point(6, 19), AutoSize = true };
        private readonly CheckedListBox checkedListBox_companions = new()
        {
            Location = new Point(6, 42),
            Size = new Size(583, 64),
            CheckOnClick = true,
            IntegralHeight = false,
        };
        private readonly TextBox textBox_product_dir = new() { Location = new Point(100, 113), Size = new Size(408, 20) };

        /// <param name="bindingsSets">The bindings sets that exist now (<see cref="OptionSets.List"/>).</param>
        /// <param name="graphicsSets">The graphics sets that exist now.</param>
        /// <param name="profile">The profile to edit, or to copy with <paramref name="clone"/>; null for a new one.</param>
        /// <param name="clone">Add a copy of <paramref name="profile"/> right after it (v0.8), with every setting copied.</param>
        internal EditProfile(AppStore store, IReadOnlyList<KeyValuePair<int?, string>> cmdrs, IReadOnlyList<string> bindingsSets,
            IReadOnlyList<string> graphicsSets, Profile? profile = null, bool clone = false)
        {
            this.store = store;
            this.source = profile;
            this.cloneOf = clone ? profile : null;
            this.existing = clone ? null : profile;
            profile ??= new Profile();

            InitializeComponent();
            if (this.cloneOf != null)
            {
                this.Text = "Clone profile";
            }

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
            else if (this.source != null)
            {
                // The profile's CMDR is gone: make the user pick one rather than silently using the first.
                this.comboBox_cmdr.SelectedIndex = -1;
            }

            this.textBox_name.Text = this.cloneOf != null ? AppStore.CopyName(profile.Name, store.Profiles.Select(p => p.Name)) : profile.Name;

            this.comboBox_game.DisplayMember = "Value";
            this.comboBox_game.ValueMember = "Key";
            this.comboBox_game.DataSource = Products.ToList();
            int productIndex = Array.FindIndex(Products, p => p.Key == profile.Product);
            if (productIndex >= 0)
            {
                this.comboBox_game.SelectedIndex = productIndex;
            }
            else if (this.source != null)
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
            addCompanionGroup(profile);
        }

        /// <summary>
        /// The "Companion apps" group: the switch, the apps to start (in list order) and the product folder override.
        /// A new profile starts with the default-on apps ticked, and the switch on if there are any.
        /// </summary>
        private void addCompanionGroup(Profile profile)
        {
            var group = new GroupBox
            {
                Text = "Companion apps",
                Size = new Size(595, CompanionGroupHeight),
                TabIndex = 6,
            };
            var note = new Label
            {
                Text = this.store.Config.CompanionAppsEnabled ? "" : "Companion apps are switched off on the Companion apps tab.",
                Location = new Point(160, 20),
                AutoSize = true,
                ForeColor = SystemColors.GrayText,
            };
            var label = new Label { Text = "Product folder", Location = new Point(6, 116), AutoSize = true };
            var browse = new Button { Text = "Browse...", Location = new Point(514, 111), Size = new Size(75, 23), UseVisualStyleBackColor = true };
            browse.Click += browseProductDir_Click;

            IReadOnlyList<CompanionApp> apps = this.store.Companions;
            bool isNew = this.source == null;
            this.checkedListBox_companions.DisplayMember = nameof(CompanionApp.Name);
            foreach (CompanionApp app in apps)
            {
                bool ticked = isNew ? app.DefaultOn : profile.CompanionAppIds.Contains(app.Id);
                this.checkedListBox_companions.Items.Add(app, ticked);
            }

            this.checkBox_companions.Checked = isNew ? apps.Any(a => a.DefaultOn) : profile.CompanionApps;
            this.checkedListBox_companions.Enabled = this.checkBox_companions.Checked;
            this.checkBox_companions.CheckedChanged += (_, _) =>
            {
                bool on = this.checkBox_companions.Checked;
                this.checkedListBox_companions.Enabled = on;
                if (on && this.checkedListBox_companions.CheckedItems.Count == 0)
                {
                    for (int i = 0; i < this.checkedListBox_companions.Items.Count; i++)
                    {
                        this.checkedListBox_companions.SetItemChecked(i, ((CompanionApp)this.checkedListBox_companions.Items[i]).DefaultOn);
                    }
                }
            };

            this.textBox_product_dir.Text = profile.ProductDir;
            this.comboBox_game.SelectedIndexChanged += (_, _) => showDetectedProductDir();
            showDetectedProductDir();

            group.Controls.AddRange([this.checkBox_companions, note, this.checkedListBox_companions, label, this.textBox_product_dir, browse]);

            // Windows may already have scaled the designer's controls for the display (it had in the v0.6 smoke test), so
            // the group's 100% layout is scaled by the factor they got, and placed below them (docs/gotchas.md).
            Control launchOptions = this.groupBox_launch_options;
            float factor = CodeLayout.Factor(launchOptions.Width, DesignedGroupWidth);
            CodeLayout.Scale(factor, [group]);
            int gap = this.button_save.Top - launchOptions.Bottom;
            int below = this.ClientSize.Height - this.button_save.Bottom;
            group.Location = new Point(launchOptions.Left, launchOptions.Bottom + gap);
            this.Controls.Add(group);
            this.button_save.Top = group.Bottom + gap;
            this.button_save.TabIndex = 7;
            this.ClientSize = new Size(this.ClientSize.Width, this.button_save.Bottom + below);
        }

        /// <summary>The detected folder as the text box's grey placeholder, so an empty box shows what "detect" finds.</summary>
        private void showDetectedProductDir()
        {
            string? detected = ProductFolder.Detect(this.store.Config.GameDir, this.comboBox_game.SelectedValue as string);
            this.textBox_product_dir.PlaceholderText = detected != null
                ? "Detected: " + detected
                : "Not found: set the game folder in Configuration, or choose the folder";
        }

        private void browseProductDir_Click(object? sender, EventArgs e)
        {
            using var dialog = new FolderBrowserDialog { Description = "The product folder (the one with EliteDangerous64.exe)", UseDescriptionForTitle = true };
            string current = this.textBox_product_dir.Text.Trim();
            string? start = current.Length > 0 ? current
                : ProductFolder.Detect(this.store.Config.GameDir, this.comboBox_game.SelectedValue as string);
            if (start != null && Directory.Exists(start))
            {
                dialog.InitialDirectory = start;
            }

            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                this.textBox_product_dir.Text = dialog.SelectedPath;
            }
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

        /// <summary>The profile as saved (a new one has its id), or null if the dialog was cancelled.</summary>
        internal Profile? Saved { get; private set; }

        private void button_save_Click(object? sender, EventArgs e)
        {
            string name = this.textBox_name.Text.Trim();
            IEnumerable<string> otherNames = this.store.Profiles.Where(p => p.Id != this.existing?.Id).Select(p => p.Name);
            string? problem = InputRules.ProfileName(name, this.existing?.Name, otherNames);
            if (problem != null)
            {
                Ui.Info(this, problem, this.Text);
                return;
            }

            bool steamAccount = steamAccountSelected;
            int? cmdrIndex = this.comboBox_cmdr.SelectedValue as int?;
            if (!steamAccount && cmdrIndex == null)
            {
                MessageBox.Show("Choose a CMDR or " + SteamAccountText + ".", this.Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            Profile edited = (this.source ?? new Profile()) with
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
                CompanionApps = this.checkBox_companions.Checked,
                CompanionAppIds = [.. this.checkedListBox_companions.CheckedItems.Cast<CompanionApp>().Select(a => a.Id)],
                ProductDir = this.textBox_product_dir.Text.Trim(),
            };

            try
            {
                if (this.existing == null)
                {
                    Saved = this.store.AddProfile(edited, this.cloneOf?.Id);
                }
                else
                {
                    this.store.UpdateProfile(edited);
                    Saved = edited;
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Nothing was saved; the dialog stays open so the edits aren't lost.
                MessageBox.Show(this, ex.Message, this.Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            this.Close();
        }
    }
}
