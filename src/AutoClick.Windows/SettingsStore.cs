using System.Security;
using System.Text.Json;
using AutoClick.Core;

namespace AutoClick.Windows;

internal sealed record SettingsLoad(ClickSettings Settings, bool HasSavedSettings, string? Warning);

internal sealed class SettingsStore(string path)
{
    public static SettingsStore ForCurrentUser() => new(Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "AutoClicker", "settings.json"));

    public SettingsLoad Load()
    {
        try
        {
            using var stream = File.OpenRead(path);
            if (stream.Length > 65536)
                throw new JsonException("Settings file is too large.");
            using var json = JsonDocument.Parse(stream);
            var root = json.RootElement;
            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("version", out var version) ||
                version.ValueKind != JsonValueKind.Number || !version.TryGetInt32(out var schema) || schema != 1 ||
                !root.TryGetProperty("baseSeconds", out var b) || b.ValueKind != JsonValueKind.Number ||
                !b.TryGetDecimal(out var baseSeconds) ||
                !root.TryGetProperty("randomSeconds", out var r) || r.ValueKind != JsonValueKind.Number ||
                !r.TryGetDecimal(out var randomSeconds))
                throw new JsonException("Missing or unsupported settings.");
            var settings = new ClickSettings(baseSeconds, randomSeconds);
            if (!settings.TryValidate(out var error))
                throw new JsonException(error);
            return new(settings, true, null);
        }
        catch (FileNotFoundException) { return new(ClickSettings.Default, false, null); }
        catch (DirectoryNotFoundException) { return new(ClickSettings.Default, false, null); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException or JsonException)
        {
            return new(ClickSettings.Default, false, "Settings unavailable or invalid; defaults loaded.");
        }
    }

    public void Save(ClickSettings settings)
    {
        if (!settings.TryValidate(out var error))
            throw new ArgumentException(error, nameof(settings));
        var directory = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(directory);
        var temp = Path.Combine(directory, $".settings-{Guid.NewGuid():N}.tmp");
        try
        {
            var data = JsonSerializer.SerializeToUtf8Bytes(new
            {
                version = 1,
                baseSeconds = settings.BaseSeconds,
                randomSeconds = settings.RandomSeconds
            });
            using (var stream = new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                stream.Write(data);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temp, path, overwrite: true);
        }
        finally
        {
            try { File.Delete(temp); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or SecurityException) { }
        }
    }
}
