using System.ComponentModel;
using System.Diagnostics;

namespace ed_min_launcher_gui
{
    /// <summary>
    /// Secondary windows (v0.7, docs/decisions/v0.7.md): a second account launched alongside the main window. It shows
    /// the profiles and the console, launches as usual and writes nothing: no settings (its store is read-only), no
    /// bindings or graphics swap, no companion apps, no log file. Part of <see cref="MainForm"/>.
    /// </summary>
    public partial class MainForm
    {
        /// <summary>Started with <c>--secondary</c>.</summary>
        private readonly bool secondary;

        /// <summary>
        /// Takes the Configuration and Companion apps tabs out before <c>OnLoad</c>, so the window zoom never snapshots
        /// them. They're kept (the code still fills their controls) and disposed with the window.
        /// </summary>
        private void enterSecondaryMode()
        {
            TabPage[] removed = [this.tabPage_config, this.tabPage_companions];
            foreach (TabPage page in removed)
            {
                this.tabControl1.TabPages.Remove(page);
            }

            Disposed += (_, _) =>
            {
                foreach (TabPage page in removed)
                {
                    page.Dispose();
                }
            };
        }

        /// <summary>Once per launch in a secondary window, when the profile has a set that a main window would switch in.</summary>
        private void logSetsNotSwitched(int profileId)
        {
            Profile? profile = this.store.GetProfile(profileId);
            if (!this.secondary || profile == null)
            {
                return;
            }

            foreach (OptionsKind kind in new[] { OptionsKind.Bindings, OptionsKind.Graphics })
            {
                string set = profile.OptionsSet(kind);
                if (set.Length > 0)
                {
                    string noun = kind.FolderName.ToLowerInvariant();
                    log("Secondary window: " + noun + " set " + set + " isn't switched in, so the game uses its current " + noun
                        + ". Switching sets happens only in the main window.");
                }
            }
        }

        /// <summary>Starts this exe again as a secondary window on the same settings folder.</summary>
        private void button_open_secondary_Click(object? sender, EventArgs e)
        {
            const string title = "Open secondary window";
            string? exe = Environment.ProcessPath;
            if (exe == null)
            {
                MessageBox.Show(this, "Couldn't find this program's own path.", title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var psi = new ProcessStartInfo(exe) { UseShellExecute = false };
            psi.ArgumentList.Add(StartupArgs.SecondaryOption);
            psi.ArgumentList.Add(StartupArgs.DataDirOption);
            psi.ArgumentList.Add(this.store.FolderPath);
            // A secondary window never logs in through Steam: only the main window Steam started does (v0.8).
            SteamLaunch.RemoveVariables(psi.Environment);
            try
            {
                using Process? started = Process.Start(psi);
                log("Opened a secondary window.");
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                MessageBox.Show(this, "Couldn't open a secondary window: " + ex.Message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }
    }
}
