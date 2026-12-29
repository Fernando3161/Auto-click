using Microsoft.Win32;

namespace AutoClick.Windows;

internal interface IStartupStore
{
    string? Read();
    byte[]? ReadApproval();
    void Write(string command);
    void Remove();
}

internal enum StartupState { Disabled, Current, Stale, Blocked, Unknown }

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
        if (!string.Equals(existing, BuildCommand(exePath), StringComparison.OrdinalIgnoreCase))
            return StartupState.Stale;

        // Explorer's StartupApproved data is undocumented. Read known states only.
        // Leave changes to Windows Settings, including any future formats.
        return store.ReadApproval() switch
        {
            null or [2 or 6, 0, 0, 0, ..] => StartupState.Current,
            [3 or 7, 0, 0, 0, ..] => StartupState.Blocked,
            _ => StartupState.Unknown
        };
    }

    public void SetEnabled(bool enabled)
    {
        var expected = enabled ? BuildCommand(exePath) : null;
        if (expected is not null)
            store.Write(expected);
        else
            store.Remove();
        if (!string.Equals(store.Read(), expected, StringComparison.OrdinalIgnoreCase))
            throw new IOException("Windows did not retain the startup change.");
    }
}

internal sealed class RegistryStartupStore : IStartupStore
{
    private const string RunPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    internal const string ValueName = "Fernando3161.AutoClicker";

    public byte[]? ReadApproval()
    {
        using var key = Registry.CurrentUser.OpenSubKey(
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run");
        var value = key?.GetValue(ValueName);
        return value is null ? null : value as byte[] ?? [];
    }

    public string? Read()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunPath, writable: false);
        var value = key?.GetValue(ValueName, null, RegistryValueOptions.DoNotExpandEnvironmentNames);
        return value is null ? null : value as string ?? string.Empty;
    }

    public void Write(string command)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunPath, writable: true)
            ?? throw new IOException("Could not open startup registry key.");
        key.SetValue(ValueName, command, RegistryValueKind.String);
    }

    public void Remove()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunPath, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
