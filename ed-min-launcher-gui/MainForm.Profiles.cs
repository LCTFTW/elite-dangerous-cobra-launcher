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

        /// <summary>Renames the selected CMDR (v0.14): only the name shown here, the alias is min-ed-launcher's.</summary>
        private void button_config_cmdr_rename_Click(object? sender, EventArgs e)
        {
            const string title = "Rename CMDR";
            Cmdr? cmdr = this.store.GetCmdr(this.listBox_config_cmdr.SelectedValue as int?);
            if (cmdr == null)
            {
                Ui.Info(this, "Select a CMDR first.", title);
                return;
            }

            string? name = NamePrompt.Ask(this, title, "New name (the alias '" + cmdr.Alias + "' stays):", cmdr.Username, InputRules.CmdrName);
            if (name != null && trySave(title, () => this.store.RenameCmdr(cmdr.Index, name)))
            {
                refreshLists();
            }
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
        /// The right-click menus of the two CMDR lists (v0.14) and double-click to rename. Launch is only in the
        /// launch panel's, Move up and Move down only in the Profiles tab's. The Steam account row and a secondary window have only Launch.
        /// </summary>
        private void initCmdrMenu()
        {
            addCmdrMenu(this.listBox_cmdrs, onConfigCmdr, newLaunchItem());
            if (!this.secondary)
            {
                addCmdrMenu(this.listBox_config_cmdr, action => action(), launch: null);
            }
        }

        /// <param name="run">Runs an action on the clicked CMDR: the actions work on the Profiles tab's selection.</param>
        private void addCmdrMenu(ListBox list, Action<Action> run, ToolStripMenuItem? launch)
        {
            void rename() => run(() => button_config_cmdr_rename_Click(this, EventArgs.Empty));
            var up = new ToolStripMenuItem("Move up", null, (_, _) => moveSelectedCmdr(down: false));
            var down = new ToolStripMenuItem("Move down", null, (_, _) => moveSelectedCmdr(down: true));
            ToolStripItem[] moves = launch == null ? [up, down] : [];
            ToolStripItem[] items = this.secondary ? [] :
            [
                new ToolStripMenuItem("Rename...", null, (_, _) => rename()),
                new ToolStripMenuItem("Log in...", null, (_, _) => run(() => button_config_cmdr_login_Click(this, EventArgs.Empty))),
                .. moves,
                new ToolStripMenuItem("Delete", null, (_, _) => run(() => button_config_cmdr_delete_Click(this, EventArgs.Empty))),
            ];
            addListMenu(list, launch, items, () =>
            {
                // The launch panel's Steam account row isn't a CMDR.
                List<int> order = [.. this.store.Cmdrs.Select(c => c.Index)];
                int position = list.SelectedValue is int key ? order.IndexOf(key) : -1;
                up.Enabled = position > 0;
                down.Enabled = position < order.Count - 1;
                return position >= 0;
            });
            if (!this.secondary)
            {
                list.MouseDoubleClick += (_, e) =>
                {
                    if (isDoubleClickOnItem(list, e))
                    {
                        rename();
                    }
                };
            }
        }

        /// <summary>Runs a Profiles tab CMDR action on the CMDR selected in the launch panel.</summary>
        private void onConfigCmdr(Action action)
        {
            if (selectedAccount() is { IsSteam: false, CmdrIndex: int index })
            {
                this.listBox_config_cmdr.SelectedValue = (int?)index;
                action();
            }
        }

        /// <summary>
        /// The right-click menus of the two profile lists (v0.8) and double-click to edit. Launch is only in the
        /// launch panel's, Move up and Move down only in the Profiles tab's (v0.14). A secondary window has only Launch: it has no Configuration tab.
        /// </summary>
        private void initProfileMenu()
        {
            addProfileMenu(this.listBox_profiles, newLaunchItem());
            if (!this.secondary)
            {
                addProfileMenu(this.listBox_config_profiles, launch: null);
            }
        }

        private void addProfileMenu(ListBox list, ToolStripMenuItem? launch)
        {
            var up = new ToolStripMenuItem("Move up", null, (_, _) => moveProfile(list, down: false));
            var down = new ToolStripMenuItem("Move down", null, (_, _) => moveProfile(list, down: true));
            ToolStripItem[] moves = launch == null ? [up, down] : [];
            ToolStripItem[] items = this.secondary ? [] :
            [
                new ToolStripMenuItem("Edit...", null, (_, _) => editOrClone(list, clone: false)),
                new ToolStripMenuItem("Clone...", null, (_, _) => editOrClone(list, clone: true)),
                .. moves,
                new ToolStripMenuItem("Delete", null, (_, _) => deleteProfile(list)),
            ];
            addListMenu(list, launch, items, () =>
            {
                up.Enabled = list.SelectedIndex > 0;
                down.Enabled = list.SelectedIndex < list.Items.Count - 1;
                return true;
            });
            if (!this.secondary)
            {
                list.MouseDoubleClick += (_, e) =>
                {
                    if (isDoubleClickOnItem(list, e))
                    {
                        editOrClone(list, clone: false);
                    }
                };
            }
        }

        private ToolStripMenuItem newLaunchItem() => new("Launch", null, (_, _) => button_launch_Click(this.button_launch, EventArgs.Empty));

        /// <summary>
        /// Gives <paramref name="list"/> a right-click menu: <paramref name="launch"/> (if any), then <paramref name="items"/>.
        /// A right-click selects the row under the mouse first; on empty space there is no menu. The menu key opens it for
        /// the selected row.
        /// </summary>
        /// <param name="opening">Greys out items for the selected row; returns false if <paramref name="items"/> don't apply to it.</param>
        private void addListMenu(ListBox list, ToolStripMenuItem? launch, ToolStripItem[] items, Func<bool> opening)
        {
            if (launch != null && items.Length > 0)
            {
                items = [new ToolStripSeparator(), .. items];
            }

            var menu = new ContextMenuStrip();
            if (launch != null)
            {
                menu.Items.Add(launch);
            }

            menu.Items.AddRange(items);
            bool onEmptySpace = false;
            list.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Right)
                {
                    int index = list.IndexFromPoint(e.Location);
                    onEmptySpace = index < 0;
                    if (index >= 0)
                    {
                        list.SelectedIndex = index;
                    }
                }
            };
            // The button can be released outside the list, and then no menu opens to clear it: the menu key must still work.
            list.KeyDown += (_, _) => onEmptySpace = false;
            menu.Opening += (_, e) =>
            {
                bool cancel = onEmptySpace || list.SelectedIndex < 0;
                onEmptySpace = false;
                if (cancel)
                {
                    e.Cancel = true;
                    return;
                }

                menu.Font = list.Font;   // follows the window zoom
                if (launch != null)
                {
                    launch.Enabled = this.button_launch.Enabled && this.launch.State == LaunchState.Idle;
                }

                bool applies = opening();
                foreach (ToolStripItem item in items)
                {
                    item.Visible = applies;
                }
            };
            list.ContextMenuStrip = menu;
            this.Disposed += (_, _) => menu.Dispose();
        }

        private static bool isDoubleClickOnItem(ListBox list, MouseEventArgs e) =>
            e.Button == MouseButtons.Left && list.IndexFromPoint(e.Location) >= 0;

        /// <summary>Moves the profile selected in <paramref name="list"/> one place; the selection follows it (owner, 2026-12-08).</summary>
        private void moveProfile(ListBox list, bool down)
        {
            if (list.SelectedValue is int id)
            {
                move(down ? "Move profile down" : "Move profile up", () => this.store.MoveProfile(id, down));
            }
        }

        /// <summary>Moves the CMDR selected on the Profiles tab one place (v0.14); the selection follows it.</summary>
        private void moveSelectedCmdr(bool down)
        {
            if (this.listBox_config_cmdr.SelectedValue is int index)
            {
                move(down ? "Move CMDR down" : "Move CMDR up", () => this.store.MoveCmdr(index, down));
            }
        }

        private void move(string title, Func<bool> change)
        {
            bool moved = false;
            if (trySave(title, () => moved = change()) && moved)
            {
                refreshLists();
            }
        }

        private void button_config_profiles_delete_Click(object sender, EventArgs e) => deleteProfile(this.listBox_config_profiles);

        /// <summary>Deletes the profile selected in <paramref name="list"/>, after asking.</summary>
        private void deleteProfile(ListBox list)
        {
            Profile? profile = this.store.GetProfile(list.SelectedValue as int?);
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
