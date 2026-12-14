namespace AutoClick.Windows;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        var startInTray = args.Contains("--tray", StringComparer.OrdinalIgnoreCase);
        using var instance = InstanceLease.TryAcquire();
        if (instance is null)
        {
            if (!startInTray)
                MessageBox.Show("AutoClicker is already running. Open it from the system tray.",
                    "AutoClicker", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var context = new ApplicationContext();
        using var form = new MainForm();
        form.FormClosed += (_, _) => context.ExitThread();
        form.InitializeRuntime();
        if (!startInTray)
            form.Show();
        Application.Run(context);
    }
}
