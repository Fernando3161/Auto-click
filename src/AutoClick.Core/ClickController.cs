namespace AutoClick.Core;

public readonly record struct ScreenPoint(int X, int Y);

public interface ICursorProvider
{
    ScreenPoint Capture();
}

/// <summary>False means temporarily blocked, with no input sent. Failures throw.</summary>
public interface IClickSink
{
    bool TryClick(ScreenPoint target);
}

public enum ClickState { Stopped, Starting, Running, Stopping }

public sealed record ClickSnapshot(ClickState State, ScreenPoint? Target, long ClickCount, string? Error, bool WaitingForTarget);

/// <summary>Serializes transitions and synchronous dispatch. Waiting never holds the gate.</summary>
public sealed class ClickController(
    ICursorProvider cursor, IClickSink sink, IntervalPolicy intervals, IClickDelay delay) : IAsyncDisposable
{
    private readonly object gate = new();
    private Session? session;
    private ClickState state = ClickState.Stopped;
    private ScreenPoint? target;
    private long count;
    private bool waitingForTarget;
    private string? error;
    private bool disposed;

    private sealed class Session(ClickSettings settings, ScreenPoint target)
    {
        public ClickSettings Settings { get; } = settings;
        public ScreenPoint Target { get; } = target;
        public CancellationTokenSource Cancellation { get; } = new();
        public Task Worker { get; set; } = Task.CompletedTask;
    }

    public ClickSnapshot Snapshot
    {
        get { lock (gate) return new(state, target, count, error, waitingForTarget); }
    }

    public bool Start(ClickSettings settings)
    {
        lock (gate)
        {
            ObjectDisposedException.ThrowIf(disposed, this);
            if (session is not null)
                return false;
            if (!settings.TryValidate(out var validationError))
            {
                error = validationError;
                return false;
            }

            state = ClickState.Starting;
            error = null;
            count = 0;
            try
            {
                var captured = cursor.Capture();
                target = captured;
                // The first dispatch is synchronous, before any wait or worker begins.
                Dispatch(captured);
                var next = new Session(settings, captured);
                session = next;
                state = ClickState.Running;
                next.Worker = Task.Run(() => RunAsync(next));
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                target = null;
                state = ClickState.Stopped;
                return false;
            }
        }
    }

    public Task StopAsync()
    {
        lock (gate)
        {
            var current = session;
            if (current is null)
                return Task.CompletedTask;

            if (state != ClickState.Stopping)
            {
                state = ClickState.Stopping;
                current.Cancellation.Cancel();
            }
            return current.Worker;
        }
    }

    /// <summary>Stop if active, otherwise start. A toggle during stopping joins the same stop.</summary>
    public Task ToggleAsync(ClickSettings settings)
    {
        lock (gate)
        {
            if (session is not null)
                return StopAsync();
            Start(settings);
            return Task.CompletedTask;
        }
    }

    private void Dispatch(ScreenPoint point)
    {
        waitingForTarget = !sink.TryClick(point);
        if (!waitingForTarget)
            count++;
    }

    private async Task RunAsync(Session current)
    {
        var token = current.Cancellation.Token;
        string? failure = null;
        try
        {
            while (true)
            {
                token.ThrowIfCancellationRequested();
                // Retry only the pending click. Start a fresh interval after it succeeds.
                var nextDelay = waitingForTarget ? TimeSpan.FromMilliseconds(100) : intervals.Next(current.Settings);
                await delay.WaitAsync(nextDelay, token).ConfigureAwait(false);
                lock (gate)
                {
                    if (token.IsCancellationRequested || state != ClickState.Running)
                        break;
                    Dispatch(current.Target);
                }
            }
        }
        catch (OperationCanceledException) when (token.IsCancellationRequested) { }
        catch (Exception ex)
        {
            failure = ex.Message;
        }
        finally
        {
            lock (gate)
            {
                if (failure is not null)
                    error = failure;
                state = ClickState.Stopped;
                waitingForTarget = false;
                target = null;
                session = null;
                current.Cancellation.Dispose();
            }
        }
    }

    public async ValueTask DisposeAsync()
    {
        Task pending;
        lock (gate)
        {
            disposed = true;
            pending = StopAsync();
        }
        await pending.ConfigureAwait(false);
    }
}
