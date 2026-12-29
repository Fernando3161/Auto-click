using AutoClick.Core;
using Xunit;

namespace AutoClick.Windows.Tests;

public sealed class LifecycleTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "AutoClicker-tests-" + Guid.NewGuid().ToString("N"));
    private string Config => Path.Combine(folder, "settings.json");

    [Fact]
    public void MissingSettingsUsesDefaultsWithoutWriting()
    {
        var result = new SettingsStore(Config).Load();
        Assert.Equal(ClickSettings.Default, result.Settings);
        Assert.False(result.HasSavedSettings);
        Assert.Null(result.Warning);
        Assert.False(File.Exists(Config));
    }

    [Fact]
    public void SavedSettingsRoundTripAndReplaceWithoutActiveState()
    {
        var store = new SettingsStore(Config);
        store.Save(new(10.5m, 5m));
        store.Save(new(2.25m, 0.75m));
        var loaded = store.Load();
        Assert.Equal(new ClickSettings(2.25m, 0.75m), loaded.Settings);
        Assert.True(loaded.HasSavedSettings);
        Assert.Null(loaded.Warning);
        using var json = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Config));
        Assert.Equal(new[] { "version", "baseSeconds", "randomSeconds" },
            json.RootElement.EnumerateObject().Select(p => p.Name).ToArray());
        Assert.Equal(Config, Assert.Single(Directory.GetFiles(folder)));
    }

    [Theory]
    [InlineData("{bad json")]
    [InlineData("{\"version\":2,\"baseSeconds\":10,\"randomSeconds\":0}")]
    [InlineData("{\"version\":1,\"baseSeconds\":0,\"randomSeconds\":0}")]
    [InlineData("{\"version\":1,\"baseSeconds\":10}")]
    [InlineData("{\"version\":1,\"baseSeconds\":\"10\",\"randomSeconds\":0}")]
    public void MalformedOrUnsupportedSettingsUseSafeDefaults(string content)
    {
        Directory.CreateDirectory(folder);
        File.WriteAllText(Config, content);
        var loaded = new SettingsStore(Config).Load();
        Assert.Equal(ClickSettings.Default, loaded.Settings);
        Assert.False(loaded.HasSavedSettings);
        Assert.NotNull(loaded.Warning);
        Assert.Equal(content, File.ReadAllText(Config));
    }

    [Fact]
    public void InvalidSavePreservesLastValidSettings()
    {
        var store = new SettingsStore(Config);
        store.Save(new(3m, 2m));
        Assert.Throws<ArgumentException>(() => store.Save(new(0, 0)));
        Assert.Equal(new ClickSettings(3, 2), store.Load().Settings);
    }

    [Fact]
    public void StartupIsExplicitAndReversibleWithQuotedPath()
    {
        var fake = new FakeStartup();
        var registration = new StartupRegistration(fake, @"C:\My Tools\AutoClicker.exe");
        Assert.Equal(StartupState.Disabled, registration.ReadState());
        Assert.Null(fake.Command);
        registration.SetEnabled(true);
        Assert.Equal("\"C:\\My Tools\\AutoClicker.exe\" --tray", fake.Command);
        Assert.Equal(StartupState.Current, registration.ReadState());
        registration.SetEnabled(false);
        Assert.Null(fake.Command);
        Assert.Equal(StartupState.Disabled, registration.ReadState());
    }

    [Fact]
    public void StartupReflectsWindowsOverridesWithoutOverridingUserChoice()
    {
        var fake = new FakeStartup { Approval = [3, 0, 0, 0, 12] };
        var registration = new StartupRegistration(fake, @"C:\Tools\AutoClicker.exe");
        Assert.Equal(StartupState.Disabled, registration.ReadState());
        registration.SetEnabled(true);
        Assert.Equal(StartupState.Blocked, registration.ReadState());
        fake.Approval = [7, 0, 0, 0];
        Assert.Equal(StartupState.Blocked, registration.ReadState());
        fake.Approval = [2, 0, 0, 0];
        Assert.Equal(StartupState.Current, registration.ReadState());
        fake.Approval = [6, 0, 0, 0];
        Assert.Equal(StartupState.Current, registration.ReadState());
        fake.Approval = [3];
        Assert.Equal(StartupState.Unknown, registration.ReadState());
        fake.Approval = [99, 0, 0, 0];
        Assert.Equal(StartupState.Unknown, registration.ReadState());
        registration.SetEnabled(false);
        Assert.Equal(StartupState.Disabled, registration.ReadState());
    }

    [Fact]
    public void StartupChecksThatWindowsRetainedTheCommand()
    {
        var fake = new FakeStartup { IgnoreWrite = true };
        var registration = new StartupRegistration(fake, @"C:\Tools\AutoClicker.exe");
        Assert.Throws<IOException>(() => registration.SetEnabled(true));
        Assert.Equal(StartupState.Disabled, registration.ReadState());
    }

    [Fact]
    public void StalePathIsReportedAndExplicitReenableUpdatesIt()
    {
        var fake = new FakeStartup { Command = "\"C:\\Old\\AutoClicker.exe\" --tray" };
        var registration = new StartupRegistration(fake, @"C:\New\AutoClicker.exe");
        Assert.Equal(StartupState.Stale, registration.ReadState());
        Assert.Contains("Old", fake.Command!);
        registration.SetEnabled(true);
        Assert.Equal(StartupState.Current, registration.ReadState());
        Assert.Contains("New", fake.Command!);
    }

    [Fact]
    public void StartupWriteFailureDoesNotPretendSuccess()
    {
        var fake = new FakeStartup { Denied = true };
        var registration = new StartupRegistration(fake, @"C:\Tools\AutoClicker.exe");
        Assert.Throws<UnauthorizedAccessException>(() => registration.SetEnabled(true));
        Assert.Equal(StartupState.Disabled, registration.ReadState());
    }

    [Theory]
    [InlineData("AutoClicker.exe")]
    [InlineData(@"C:\Tools\script.bat")]
    [InlineData("C:\\bad\"path\\AutoClicker.exe")]
    public void InvalidStartupPathIsRejected(string path) =>
        Assert.Throws<ArgumentException>(() => StartupRegistration.BuildCommand(path));

    [Fact]
    public void NamedInstanceLeaseRejectsDuplicateAndReleasesOnExit()
    {
        var name = @"Local\AutoClicker-test-" + Guid.NewGuid().ToString("N");
        using (var first = InstanceLease.TryAcquire(name))
        {
            Assert.NotNull(first);
            Assert.Null(InstanceLease.TryAcquire(name));
        }
        using var next = InstanceLease.TryAcquire(name);
        Assert.NotNull(next);
    }

    public void Dispose()
    {
        if (Directory.Exists(folder))
            Directory.Delete(folder, recursive: true);
    }

    private sealed class FakeStartup : IStartupStore
    {
        public string? Command { get; set; }
        public byte[]? Approval { get; set; }
        public byte[]? ReadApproval() => Approval;
        public bool IgnoreWrite { get; init; }
        public bool Denied { get; init; }
        public string? Read() => Command;
        public void Write(string command)
        {
            if (Denied) throw new UnauthorizedAccessException();
            if (!IgnoreWrite) Command = command;
        }
        public void Remove() => Command = null;
    }
}
