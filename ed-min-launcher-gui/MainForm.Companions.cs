namespace ed_min_launcher_gui
{
    /// <summary>
    /// The Companion apps tab's side of a launch (v0.6; v0.11: the launch's companion apps are in
    /// <see cref="LaunchCoordinator"/>). Part of <see cref="MainForm"/>.
    /// </summary>
    public partial class MainForm
    {
        private void initCompanions()
        {
            this.companionsPage.StartedByLaunch = this.launch.StartedByLaunch;
            this.companionsPage.StartForLaunch = this.launch.StartForLaunchAsync;
        }
    }
}
