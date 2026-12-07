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
            Application.Run(new MainForm());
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
