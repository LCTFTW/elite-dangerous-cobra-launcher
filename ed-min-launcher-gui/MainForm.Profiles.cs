namespace ed_min_launcher_gui
{
    /// <summary>The CMDRs and Profiles tabs, and the profile lists. Part of <see cref="MainForm"/>.</summary>
    public partial class MainForm
    {
        /// <summary>Rebinds the three lists from the store, keeping each selection by id where possible.</summary>
        private void refreshLists()
        {
            List<KeyValuePair<int?, string>> profiles = getProfiles();

            // The launch list falls back to the last launched profile.
            bindList(this.listBox_profiles, profiles, (this.listBox_profiles.SelectedValue as int?) ?? this.store.Config.LastProfileId);
            bindList(this.listBox_config_profiles, profiles, this.listBox_config_profiles.SelectedValue as int?);
            refreshCmdrList();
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
        /// Rebinds the Config tab's CMDR list with each alias's login status, if any text changed.
        /// Also runs when the window is activated, so a login done in another window shows up.
        /// </summary>
        private void refreshCmdrList()
        {
            // Logins are min-ed-launcher's, so always look in its real folder, even with a dev data folder.
            string minEdLauncherFolder = AppFolders.MinEdLauncher();
            List<KeyValuePair<int?, string>> cmdrs = this.store.Cmdrs
                .Select(c => new KeyValuePair<int?, string>(
                    c.Index, LoginStatus.Label(cmdrText(c), LoginStatus.HasStoredLogin(minEdLauncherFolder, c.Alias))))
                .ToList();

            if (this.listBox_config_cmdr.DataSource is List<KeyValuePair<int?, string>> current && current.SequenceEqual(cmdrs))
            {
                return;
            }

            bindList(this.listBox_config_cmdr, cmdrs, this.listBox_config_cmdr.SelectedValue as int?);
        }

        private void MainForm_Activated(object? sender, EventArgs e) => refreshCmdrList();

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
                + (usedBy.Count > 0 ? nl + "These profiles will have no CMDR until you pick one in Edit: " + string.Join(", ", usedBy) + "." : "")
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

        private void button_config_profiles_add_Click(object sender, EventArgs e)
        {
            using Form profileForm = new EditProfile(this.store, getCommanders(), this.bindingsPage.ListSets(), this.graphicsPage.ListSets());
            FormZoom.ZoomDialog(profileForm, Zoom);
            profileForm.ShowDialog(this);
            refreshLists();
        }

        private void button_config_profiles_edit_Click(object sender, EventArgs e)
        {
            Profile? profile = this.store.GetProfile(this.listBox_config_profiles.SelectedValue as int?);
            if (profile == null)
            {
                Ui.Info(this, "Select a profile first.", "Edit profile");
                return;
            }

            using Form profileForm = new EditProfile(this.store, getCommanders(), this.bindingsPage.ListSets(), this.graphicsPage.ListSets(), profile);
            FormZoom.ZoomDialog(profileForm, Zoom);
            profileForm.ShowDialog(this);
            refreshLists();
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
