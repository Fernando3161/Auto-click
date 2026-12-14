namespace AutoClick.Windows;

/// <summary>Session-local named mutex, held until exit on the owning startup thread.</summary>
internal sealed class InstanceLease : IDisposable
{
    internal const string Name = @"Local\Fernando3161.AutoClicker.7C61FD4B";
    private Mutex? mutex;
    private InstanceLease(Mutex owned) => mutex = owned;

    public static InstanceLease? TryAcquire(string name = Name)
    {
        var candidate = new Mutex(initiallyOwned: true, name, out var created);
        if (created)
            return new InstanceLease(candidate);
        candidate.Dispose();
        return null;
    }

    public void Dispose()
    {
        var owned = mutex;
        if (owned is null)
            return;
        mutex = null;
        owned.ReleaseMutex();
        owned.Dispose();
    }
}
