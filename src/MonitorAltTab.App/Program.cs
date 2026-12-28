namespace MonitorAltTab.App;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, @"Local\monitor-alt-tab-single-instance", out var first);
        if (!first)
        {
            MessageBox.Show("monitor-alt-tab is already running. Look for its icon in the tray.", "monitor-alt-tab");
            return;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new TrayContext());
    }
}
