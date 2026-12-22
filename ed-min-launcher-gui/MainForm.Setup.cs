namespace ed_min_launcher_gui
{
    /// <summary>The first-start setup (v0.8.1): shown on a fresh start or with <c>--setup</c>. Part of <see cref="MainForm"/>.</summary>
    public partial class MainForm
    {
        /// <summary>
        /// Shows <see cref="SetupWizard"/>, then the saved changes, and opens the editor of the profile it created.
        /// Cancel keeps what each page saved.
        /// </summary>
        private void runSetup()
        {
            if (windowClosing)
            {
                return;
            }

            log("First-start setup. To run it again later, start Cobra Launcher with " + StartupArgs.SetupOption + ".");
            Profile? created;
            using (var setup = new SetupWizard(this.store, AppInstall.LaunchPath(), log, openLogin,
                       MinEdLauncherInstaller.GetReleasesAsync, OptionsSwap.DefaultOptionsFolder(), KnownApps.DetectReal()))
            {
                FormZoom.ZoomDialog(setup, Zoom);
                setup.ShowDialog(this);
                created = setup.CreatedProfile;
            }

            if (windowClosing)
            {
                return;
            }

            refreshUiData();
            if (created == null)
            {
                log("Setup closed. What it saved is kept; add a profile under Configuration → Profiles.");
                return;
            }

            log("Setup created profile " + created.Name + ".");
            this.listBox_profiles.SelectedValue = (int?)created.Id;
            // v0.10: and its account, which the setup saved as the last launched one (if the list shows it).
            if (LaunchTexts.AccountKey(this.store.RememberedAccount(this.startedBySteam)) is int key && listedAccountKeys().Contains(key))
            {
                this.listBox_cmdrs.SelectedValue = (int?)key;
            }

            this.listBox_config_profiles.SelectedValue = (int?)created.Id;
            if (this.store.GetProfile(created.Id) is Profile profile)
            {
                showProfileEditor(profile, clone: false, null);
            }
        }
    }
}
