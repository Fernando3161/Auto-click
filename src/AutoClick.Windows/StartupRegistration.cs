using Microsoft.Win32;

namespace AutoClick.Windows;

internal interface IStartupStore
{
    string? Read();
    void Write(string command);
    void Remove();
}

internal enum StartupState { Disabled, Current, Stale }

internal sealed class StartupRegistration(IStartupStore store, string exePath)
{
    public static string BuildCommand(string path)
    {
        if (!Path.IsPathFullyQualified(path) || path.Contains('"') ||
            !string.Equals(Path.GetExtension(path), ".exe", StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Startup requires a full executable path.", nameof(path));

        var command = $"\"{path}\" --tray";
        if (command.Length > 260)
            throw new ArgumentException("Startup executable path is too long for Windows Run.", nameof(path));
        return command;
    }

    public StartupState ReadState()
    {
        var existing = store.Read();
        if (existing is null)
            return StartupState.Disabled;
        return string.Equals(existing, BuildCommand(exePath), StringComparison.OrdinalIgnoreCase)
            ? StartupState.Current : StartupState.Stale;
    }

    public void SetEnabled(bool enabled)
    {
        if (enabled)
            store.Write(BuildCommand(exePath));
        else
            store.Remove();
    }
}

internal sealed class RegistryStartupStore : IStartupStore
{
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string ValueName = "Fernando3161.AutoClicker";

    public string? Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunPath, writable: false);
        var value = key?.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        return value is null ? null : value as string ?? string.Empty;
    }

    public void Write(string command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunPath, writable: true)
            ?? throw new InvalidOperationException("Could not open startup registry key.");
        key.SetValue(ValueName, command, RegistryValueKind.String);
    }

    public void Remove()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunPath, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
