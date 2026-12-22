namespace ed_min_launcher_gui
{
    /// <summary>The Profiles tab (its CMDR and profile lists, one tab since v0.13.1), and the launch panel's lists. Part of <see cref="MainForm"/>.</summary>
    public partial class MainForm
    {
        /// <summary>Rebinds the lists from the store, keeping each selection by id where possible.</summary>
        private void refreshLists()
        {
            List<KeyValuePair<int?, string>> profiles = getProfiles();

            // The launch list falls back to the last launched profile. A rebind isn't the user picking a profile, so it
            // never pre-selects that profile's CMDR.
            bool wasRebinding = this.rebindingLaunchLists;
            this.rebindingLaunchLists = true;
            try
            {
                bindList(this.listBox_profiles, profiles, (this.listBox_profiles.SelectedValue as int?) ?? this.store.Config.LastProfileId);
            }
            finally
            {
                this.rebindingLaunchLists = wasRebinding;
            }

            bindList(this.listBox_config_profiles, profiles, this.listBox_config_profiles.SelectedValue as int?);
            refreshCmdrList();
            showLaunchSelection();
            if (this.secondary)
            {
                return;   // no sets tabs
            }

            foreach (OptionSetsPage page in this.optionPages)
            {
                page.RefreshList();
            }
        }

        /// <summary>
        /// Binds a typed list (so an empty list also clears the box). Selects <paramref name="selectKey"/> if it's
        /// still there, else the neighbour of the old selection (after a delete), else the first item.
        /// </summary>
        private static void bindList(ListBox list, List<KeyValuePair<int?, string>> items, int? selectKey)
        {
            int oldIndex = list.SelectedIndex;

            list.DataSource = null;
            list.DisplayMember = "Value";
            list.ValueMember = "Key";
            list.DataSource = items;

            int index = selectKey == null ? -1 : items.FindIndex(kv => kv.Key == selectKey);
            if (index < 0 && items.Count > 0)
            {
                index = oldIndex >= 0 ? Math.Min(oldIndex, items.Count - 1) : 0;
            }

            list.SelectedIndex = Math.Min(index, list.Items.Count - 1);
        }

        /// <summary>
        /// Rebinds the two CMDR lists with each alias's login status, if any text changed: the Config tab's, and the
        /// launch panel's (v0.10, with the Steam account first in a main window started by Steam). Also runs when the
        /// window is activated, so a login done in another window shows up. Both keep their selection by key.
        /// </summary>
        private void refreshCmdrList()
        {
            // Logins are min-ed-launcher's, so always look in its real folder, even with a dev data folder.
            string minEdLauncherFolder = AppFolders.MinEdLauncher();
            var loggedIn = this.store.Cmdrs.ToDictionary(c => c.Index, c => LoginStatus.HasStoredLogin(minEdLauncherFolder, c.Alias));
            List<KeyValuePair<int?, string>> cmdrs = this.store.Cmdrs
                .Select(c => new KeyValuePair<int?, string>(c.Index, LoginStatus.Label(cmdrText(c), loggedIn[c.Index])))
                .ToList();
            if (!(this.listBox_config_cmdr.DataSource is List<KeyValuePair<int?, string>> current && current.SequenceEqual(cmdrs)))
            {
                bindList(this.listBox_config_cmdr, cmdrs, this.listBox_config_cmdr.SelectedValue as int?);
            }

            List<KeyValuePair<int?, string>> accounts = LaunchTexts.AccountRows(this.store.Cmdrs, this.startedBySteam, c => loggedIn[c.Index]);
            if (!(this.listBox_cmdrs.DataSource is List<KeyValuePair<int?, string>> shown && shown.SequenceEqual(accounts)))
            {
                // At start: the last launch's account, else the first entry (and auto-run then doesn't launch).
                int? selected = this.listBox_cmdrs.SelectedValue as int? ?? LaunchTexts.AccountKey(this.store.RememberedAccount(this.startedBySteam));
                bindList(this.listBox_cmdrs, accounts, selected);
            }
        }

        /// <summary>The account selected in the launch panel's CMDR list, or null.</summary>
        private LaunchAccount? selectedAccount() => LaunchTexts.AccountFromKey(this.listBox_cmdrs.SelectedValue as int?);

        /// <summary>The keys in the launch panel's CMDR list.</summary>
        private List<int?> listedAccountKeys() =>
            this.listBox_cmdrs.DataSource is List<KeyValuePair<int?, string>> rows ? [.. rows.Select(r => r.Key)] : [];

        /// <summary>The user picked a profile: select its preferred CMDR, if it names one that's listed (v0.10, pre-select only).</summary>
        private void preselectCmdr()
        {
            if (this.store.GetProfile(this.listBox_profiles.SelectedValue as int?) is Profile profile
                && LaunchTexts.PreselectKey(profile, listedAccountKeys()) is int key)
            {
                this.listBox_cmdrs.SelectedValue = (int?)key;
            }
        }

        /// <summary>The launch button and summary for the selected pair.</summary>
        private void showLaunchSelection()
        {
            showLaunchButtonText();
            Profile? profile = this.store.GetProfile(this.listBox_profiles.SelectedValue as int?);
            this.launchPanel.Summary.Text = LaunchTexts.Summary(profile, profile == null ? 0 : this.launch.CompanionAppCount(profile), this.secondary);
        }

        private void MainForm_Activated(object? sender, EventArgs e)
        {
            refreshCmdrList();
            showLaunchSelection();
        }

        private List<KeyValuePair<int?, string>> getCommanders() =>
            this.store.Cmdrs.Select(c => new KeyValuePair<int?, string>(c.Index, cmdrText(c))).ToList();

        private static string cmdrText(Cmdr c) => "CMDR " + c.Username + " [" + c.Alias + "]";

        private List<KeyValuePair<int?, string>> getProfiles() =>
            this.store.Profiles.Select(p => new KeyValuePair<int?, string>(p.Id, p.Name)).ToList();

        private void button_config_cmdr_delete_Click(object sender, EventArgs e)
        {
            int? index = this.listBox_config_cmdr.SelectedValue as int?;
            if (index == null)
            {
                Ui.Info(this, "Select a CMDR first.", "Delete CMDR");
                return;
            }

            Cmdr? cmdr = this.store.GetCmdr(index);
            if (cmdr == null)
            {
                return;
            }

            IReadOnlyList<string> usedBy = this.store.ProfilesUsingCmdr(cmdr.Index);
            string nl = Environment.NewLine + Environment.NewLine;
            string question = "Delete CMDR " + cmdr.Username + " [" + cmdr.Alias + "]? This can't be undone."
                + (usedBy.Count > 0 ? nl + "These profiles will have no preferred CMDR (they launch with the selected one): " + string.Join(", ", usedBy) + "." : "")
                + nl + "min-ed-launcher's stored login for this alias stays.";
            if (!Ui.Confirm(this, question, "Delete CMDR"))
            {
                return;
            }

            // DeleteCmdr saves the profiles first, then the CMDRs: refresh either way, the first save may have worked.
            trySave("Delete CMDR", () => this.store.DeleteCmdr(cmdr.Index));
            refreshLists();
        }

        private void button_config_cmdr_add_Click(object sender, EventArgs e)
        {
            using var addCmdrForm = new AddCmdr(this.store);
            FormZoom.ZoomDialog(addCmdrForm, Zoom);
            addCmdrForm.ShowDialog(this);
            refreshLists();
        }

        /// <summary>
        /// Edits the selected CMDR's name and alias (v0.14). Not during a launch: a restart would log in with the new alias.
        /// </summary>
        private void button_config_cmdr_edit_Click(object? sender, EventArgs e)
        {
            Cmdr? cmdr = this.store.GetCmdr(this.listBox_config_cmdr.SelectedValue as int?);
            if (cmdr == null)
            {
                Ui.Info(this, "Select a CMDR first.", "Edit CMDR");
                return;
            }

            if (this.launch.State != LaunchState.Idle)
            {
                Ui.Info(this, "Stop the current launch first.", "Edit CMDR");
                return;
            }

            using var editCmdrForm = new AddCmdr(this.store, cmdr);
            FormZoom.ZoomDialog(editCmdrForm, Zoom);
            editCmdrForm.ShowDialog(this);
            refreshLists();
        }

        /// <summary>Opens min-ed-launcher's login for the selected CMDR in its own window (v0.8.1, <see cref="MinEdLauncherLogin"/>).</summary>
        private void button_config_cmdr_login_Click(object? sender, EventArgs e)
        {
            Cmdr? cmdr = this.store.GetCmdr(this.listBox_config_cmdr.SelectedValue as int?);
            if (cmdr == null)
            {
                Ui.Info(this, "Select a CMDR first.", "Log in");
                return;
            }

            openLogin(cmdr, this);
        }

        /// <summary>
        /// Explains, then opens min-ed-launcher's login for <paramref name="cmdr"/> in its own window. Not during a launch:
        /// both would use the same login. The CMDR list shows the new status when the window is activated again.
        /// </summary>
        /// <param name="near">The window the messages show over: this one, or the setup.</param>
        private void openLogin(Cmdr cmdr, Control near)
        {
            string title = "Log in CMDR " + cmdr.Username;
            if (this.launch.State != LaunchState.Idle)
            {
                Ui.Info(near, "Stop the current launch first.", title);
                return;
            }

            // It would hold the exe the install replaces.
            if (this.installing)
            {
                Ui.Info(near, "Wait until min-ed-launcher is installed, then log in.", title);
                return;
            }

            AppConfig config = this.store.Config;
            string exe = MinEdLauncherInstaller.ExeNameIn(config);
            string exePath = config.GameDir.Length > 0 ? Path.Combine(config.GameDir, exe) : exe;
            if (MinEdLauncherLogin.Problem(config.GameDir, exePath, cmdr.Alias) is string problem)
            {
                Ui.Info(near, problem, title);
                return;
            }

            if (MessageBox.Show(Ui.OwnerOf(near), MinEdLauncherLogin.Explanation, title, MessageBoxButtons.OKCancel, MessageBoxIcon.Information) != DialogResult.OK)
            {
                return;
            }

            if (MinEdLauncherLogin.Start(config.GameDir, exePath, cmdr.Alias) is string error)
            {
                log(error);
                Ui.Warn(near, error, title);
                return;
            }

            log("Opened min-ed-launcher's login for alias " + cmdr.Alias + " in its own window.");
        }

        private void button_config_profiles_add_Click(object sender, EventArgs e) => showProfileEditor(null, clone: false, null);

        private void button_config_profiles_edit_Click(object? sender, EventArgs e) => editOrClone(this.listBox_config_profiles, clone: false);

        private void button_config_profiles_clone_Click(object? sender, EventArgs e) => editOrClone(this.listBox_config_profiles, clone: true);

        /// <summary>Edits or clones the profile selected in <paramref name="list"/>.</summary>
        private void editOrClone(ListBox list, bool clone)
        {
            Profile? profile = this.store.GetProfile(list.SelectedValue as int?);
            if (profile == null)
            {
                Ui.Info(this, "Select a profile first.", clone ? "Clone profile" : "Edit profile");
                return;
            }

            showProfileEditor(profile, clone, list);
        }

        /// <summary>
        /// The profile editor: a new profile (<paramref name="profile"/> null), an edit, or a clone added after the
        /// original. A saved clone is selected in <paramref name="selectIn"/>, the list it was started from.
        /// </summary>
        private void showProfileEditor(Profile? profile, bool clone, ListBox? selectIn)
        {
            using var profileForm = new EditProfile(this.store, getCommanders(), this.bindingsPage.ListSets(), this.graphicsPage.ListSets(), profile, clone);
            FormZoom.ZoomDialog(profileForm, Zoom);
            profileForm.ShowDialog(this);
            refreshLists();
            if (clone && profileForm.Saved is Profile copy && selectIn != null)
            {
                selectIn.SelectedValue = (int?)copy.Id;
            }
        }

        /// <summary>
        /// The launch panel's own wiring (v0.10): LAUNCH, the CMDR list's right-click menu, the profile pre-selecting its
        /// CMDR, and the button and summary following both lists.
        /// </summary>
        private void initLaunchPanel()
        {
            this.button_launch.Click += button_launch_Click;
            this.listBox_profiles.SelectedIndexChanged += (_, _) =>
            {
                if (!this.rebindingLaunchLists)
                {
                    preselectCmdr();
                }

                showLaunchSelection();
            };
            this.listBox_cmdrs.SelectedIndexChanged += (_, _) => showLaunchSelection();

            // A click on the profile that's already selected changes no selection, but still pre-selects its CMDR.
            this.listBox_profiles.MouseClick += (_, e) =>
            {
                if (e.Button == MouseButtons.Left && this.listBox_profiles.IndexFromPoint(e.Location) == this.listBox_profiles.SelectedIndex
                    && this.listBox_profiles.SelectedIndex >= 0)
                {
                    preselectCmdr();
                }
            };

            // The summary counts companion apps and names sets, which other tabs change without a refresh of the lists.
            this.tabControl1.SelectedIndexChanged += (_, _) => showLaunchSelection();
            this.tabControl_config.SelectedIndexChanged += (_, _) => showLaunchSelection();
            initCmdrMenu();
        }

        /// <summary>
        /// The launch panel's CMDR list (v0.10, like the profiles' menu): right-click for Launch, Edit..., Log in... and
        /// Delete, which act as the Profiles tab's CMDR buttons do, and double-click to edit (v0.14; the Configuration list
        /// too). The Steam account row and a secondary window have only Launch.
        /// </summary>
        private void initCmdrMenu()
        {
            var launch = new ToolStripMenuItem("Launch", null, (_, _) => button_launch_Click(this.button_launch, EventArgs.Empty));
            var edit = new ToolStripMenuItem("Edit...", null, (_, _) => onConfigCmdr(() => button_config_cmdr_edit_Click(this, EventArgs.Empty)));
            var login = new ToolStripMenuItem("Log in...", null, (_, _) => onConfigCmdr(() => button_config_cmdr_login_Click(this, EventArgs.Empty)));
            var delete = new ToolStripMenuItem("Delete", null, (_, _) => onConfigCmdr(() => button_config_cmdr_delete_Click(this, EventArgs.Empty)));
            var menu = new ContextMenuStrip();
            menu.Items.Add(launch);
            if (!this.secondary)
            {
                menu.Items.AddRange([edit, login, delete]);
            }

            menu.Opening += (_, e) =>
            {
                // Only over an item, which gets selected first (so the menu acts on what the user clicked).
                int index = this.listBox_cmdrs.IndexFromPoint(this.listBox_cmdrs.PointToClient(Cursor.Position));
                if (index < 0)
                {
                    e.Cancel = true;
                    return;
                }

                this.listBox_cmdrs.SelectedIndex = index;
                menu.Font = this.listBox_cmdrs.Font;   // follows the window zoom
                bool cmdr = selectedAccount() is { IsSteam: false };
                launch.Enabled = this.button_launch.Enabled && this.launch.State == LaunchState.Idle;
                edit.Visible = cmdr;
                login.Visible = cmdr;
                delete.Visible = cmdr;
            };
            this.listBox_cmdrs.ContextMenuStrip = menu;
            this.Disposed += (_, _) => menu.Dispose();
            if (this.secondary)
            {
                return;
            }

            this.listBox_cmdrs.MouseDoubleClick += (_, e) =>
            {
                if (isDoubleClickOnItem(this.listBox_cmdrs, e))
                {
                    onConfigCmdr(() => button_config_cmdr_edit_Click(this, EventArgs.Empty));
                }
            };
            this.listBox_config_cmdr.MouseDoubleClick += (_, e) =>
            {
                if (isDoubleClickOnItem(this.listBox_config_cmdr, e))
                {
                    button_config_cmdr_edit_Click(this, EventArgs.Empty);
                }
            };
        }

        /// <summary>Runs a Profiles tab CMDR button's handler on the CMDR selected in the launch panel.</summary>
        private void onConfigCmdr(Action handler)
        {
            if (selectedAccount() is { IsSteam: false, CmdrIndex: int index })
            {
                this.listBox_config_cmdr.SelectedValue = (int?)index;
                handler();
            }
        }

        /// <summary>
        /// The launch tab's profile list (v0.8): a right-click menu (Launch, Edit..., Clone...) and double-click to edit.
        /// A secondary window has only Launch and no double-click: it has no Configuration tab. The Configuration list
        /// gets double-click to edit too.
        /// </summary>
        private void initProfileMenu()
        {
            var launch = new ToolStripMenuItem("Launch", null, (_, _) => button_launch_Click(this.button_launch, EventArgs.Empty));
            var edit = new ToolStripMenuItem("Edit...", null, (_, _) => editOrClone(this.listBox_profiles, clone: false));
            var clone = new ToolStripMenuItem("Clone...", null, (_, _) => editOrClone(this.listBox_profiles, clone: true));
            var menu = new ContextMenuStrip();
            menu.Items.Add(launch);
            if (!this.secondary)
            {
                menu.Items.AddRange([edit, clone]);
            }

            menu.Opening += (_, e) =>
            {
                // Only over an item, which gets selected first (so the menu acts on what the user clicked).
                int index = this.listBox_profiles.IndexFromPoint(this.listBox_profiles.PointToClient(Cursor.Position));
                if (index < 0)
                {
                    e.Cancel = true;
                    return;
                }

                this.listBox_profiles.SelectedIndex = index;
                menu.Font = this.listBox_profiles.Font;   // follows the window zoom
                launch.Enabled = this.button_launch.Enabled && this.launch.State == LaunchState.Idle;
                edit.Enabled = this.button_config_profiles_edit.Enabled;
                clone.Enabled = this.button_config_profiles_clone.Enabled;
            };
            this.listBox_profiles.ContextMenuStrip = menu;
            this.Disposed += (_, _) => menu.Dispose();
            if (this.secondary)
            {
                return;
            }

            this.listBox_profiles.MouseDoubleClick += (_, e) => editOnDoubleClick(this.listBox_profiles, e);
            this.listBox_config_profiles.MouseDoubleClick += (_, e) => editOnDoubleClick(this.listBox_config_profiles, e);
        }

        private static bool isDoubleClickOnItem(ListBox list, MouseEventArgs e) =>
            e.Button == MouseButtons.Left && list.IndexFromPoint(e.Location) >= 0;

        private void editOnDoubleClick(ListBox list, MouseEventArgs e)
        {
            if (isDoubleClickOnItem(list, e) && this.button_config_profiles_edit.Enabled)
            {
                editOrClone(list, clone: false);
            }
        }

        private void button_config_profiles_up_Click(object? sender, EventArgs e) => moveSelectedProfile(down: false);

        private void button_config_profiles_down_Click(object? sender, EventArgs e) => moveSelectedProfile(down: true);

        /// <summary>Moves the selected profile one place; the selection follows it (owner, 2026-12-08).</summary>
        private void moveSelectedProfile(bool down)
        {
            if (this.listBox_config_profiles.SelectedValue is not int id)
            {
                Ui.Info(this, "Select a profile first.", down ? "Move profile down" : "Move profile up");
                return;
            }

            bool moved = false;
            if (trySave(down ? "Move profile down" : "Move profile up", () => moved = this.store.MoveProfile(id, down)) && moved)
            {
                refreshLists();
            }
        }

        private void button_config_profiles_delete_Click(object sender, EventArgs e)
        {
            Profile? profile = this.store.GetProfile(this.listBox_config_profiles.SelectedValue as int?);
            if (profile == null)
            {
                Ui.Info(this, "Select a profile first.", "Delete profile");
                return;
            }

            if (!Ui.Confirm(this, "Delete profile " + profile.Name + "? This can't be undone.", "Delete profile"))
            {
                return;
            }

            // DeleteProfile saves the profiles, then may clear lastProfileId: refresh either way, the first save may have worked.
            trySave("Delete profile", () => this.store.DeleteProfile(profile.Id));
            refreshLists();
        }
    }
}
