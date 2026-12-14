namespace AutoClick.Windows;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        // Non-interactive package load check only; never registers hotkeys or emits input.
        if (args.Length == 1 && args[0] == "--package-check")
            return PackageCheck();
        ApplicationConfiguration.Initialize();
        var startInTray = args.Contains("--tray", StringComparer.OrdinalIgnoreCase);
        using var instance = InstanceLease.TryAcquire();
        if (instance is null)
        {
            if (!startInTray)
                MessageBox.Show("AutoClicker is already running. Open it from the system tray.",
                    "AutoClicker", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return 0;
        }

        using var context = new ApplicationContext();
        using var form = new MainForm();
        form.FormClosed += (_, _) => context.ExitThread();
        form.InitializeRuntime();
        if (!startInTray)
            form.Show();
        Application.Run(context);
        return 0;
    }

    private static int PackageCheck()
    {
        // Load relevant bundled assemblies and check the x64 Win32 ABI without calling user32.
        return Environment.Is64BitProcess &&
            typeof(Form).Assembly.GetName().Name == "System.Windows.Forms" &&
            AutoClick.Core.ClickSettings.Default.TryValidate(out _) &&
            System.Runtime.InteropServices.Marshal.SizeOf<NativeMethods.Input>() == 40
            ? 0 : 2;
    }
}
