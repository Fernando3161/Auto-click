namespace AutoClick.Core;

public interface IRandomSource
{
    double NextUnit();
}

public sealed class SystemRandomSource : IRandomSource
{
    public double NextUnit() => Random.Shared.NextDouble();
}

public interface IClickDelay
{
    Task WaitAsync(TimeSpan delay, CancellationToken cancellationToken);
}

/// <summary>Round timer durations up to a millisecond so fractional values do not shorten the wait.</summary>
public sealed class SystemClickDelay : IClickDelay
{
    public Task WaitAsync(TimeSpan delay, CancellationToken cancellationToken) =>
        Task.Delay(TimeSpan.FromMilliseconds(Math.Ceiling(delay.TotalMilliseconds)), cancellationToken);
}

public sealed class IntervalPolicy(IRandomSource random)
{
    public TimeSpan Next(ClickSettings settings)
    {
        if (!settings.TryValidate(out var error))
            throw new ArgumentException(error, nameof(settings));

        var seconds = settings.BaseSeconds;
        if (settings.RandomSeconds != 0)
        {
            var u = random.NextUnit();
            if (!double.IsFinite(u) || u < 0 || u >= 1)
                throw new InvalidOperationException("Random source must return a value in [0, 1).");
            seconds += settings.RandomSeconds * (decimal)u;
        }
        return TimeSpan.FromTicks(decimal.ToInt64(decimal.Ceiling(seconds * TimeSpan.TicksPerSecond)));
    }
}
