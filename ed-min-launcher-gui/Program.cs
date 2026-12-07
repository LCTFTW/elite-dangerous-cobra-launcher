namespace ed_min_launcher_gui
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (_, e) => ShowError(e.ExceptionObject as Exception);
            TaskScheduler.UnobservedTaskException += (_, e) =>
            {
                e.SetObserved();
                ShowError(e.Exception);
            };

            ApplicationConfiguration.Initialize();

            var store = new AppStore();
            if (store.LoadMessages.Count > 0)
            {
                MessageBox.Show(string.Join(Environment.NewLine + Environment.NewLine, store.LoadMessages),
                    "ed-min-launcher-gui: settings repaired", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            if (store.Config.GameDir.Length == 0 && GameDirDetector.Detect() is string gameDir)
            {
                bool hasLauncher = File.Exists(Path.Combine(gameDir, GameDirDetector.LauncherExe));
                store.UpdateConfig(c => c with
                {
                    GameDir = gameDir,
                    MinEdLauncherExecutable = hasLauncher ? GameDirDetector.LauncherExe : c.MinEdLauncherExecutable,
                });
            }

            Application.Run(new MainForm(store));
        }

        private static void ShowError(Exception? ex)
        {
            System.Diagnostics.Debug.WriteLine(ex);
            MessageBox.Show(
                ex?.Message ?? "Unknown error.",
                "ed-min-launcher-gui: unexpected error",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }
}
