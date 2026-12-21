namespace ed_min_launcher_gui
{
    /// <summary>
    /// The bottom of the main window (v0.10, docs/decisions/v0.10.md): the profile list and the CMDR list side by side (profiles left since v0.13.1),
    /// the launch summary with the server status, and LAUNCH. Only the layout: <see cref="MainForm"/> fills the lists
    /// and handles the events. A user control so it can be drawn without the main window (render previews).
    /// </summary>
    /// <remarks>
    /// <c>AutoScaleMode.Inherit</c>: the window scales it like any other child container, and the window zoom
    /// (<see cref="FormZoom"/>) snapshots its controls with the rest. No anchors: the zoom freezes them.
    /// </remarks>
    public partial class LaunchPanel : UserControl
    {
        public LaunchPanel()
        {
            InitializeComponent();
        }

        /// <summary>"Steam account" (when listed) and the CMDRs; keys from <see cref="LaunchTexts.AccountKey"/>.</summary>
        internal ListBox CmdrList => this.listBox_cmdrs;

        /// <summary>The profiles, keyed by id.</summary>
        internal ListBox ProfileList => this.listBox_profiles;

        /// <summary>What the selected profile does (<see cref="LaunchTexts.Summary"/>).</summary>
        internal Label Summary => this.label_summary;

        internal Label ServerStatus => this.label_server_status;

        internal Button LaunchButton => this.button_launch;
    }
}
