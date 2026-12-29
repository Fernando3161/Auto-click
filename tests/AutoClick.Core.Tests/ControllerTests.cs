using System.Collections.Concurrent;
using System.Threading.Channels;
using AutoClick.Core;
using Xunit;

namespace AutoClick.Core.Tests;

public sealed class ControllerTests
{
    [Fact]
    public async Task ImmediateClickLocksTargetAndRestartRecaptures()
    {
        var cursor = new FakeCursor { Point = new(-50, 10) };
        var sink = new FakeSink();
        var delay = new ManualDelay();
        await using var controller = Create(cursor, sink, delay);
        Assert.Equal(ClickState.Stopped, controller.Snapshot.State);
        Assert.True(controller.Start(new(10.5m, 5m)));
        Assert.Equal(new ScreenPoint(-50, 10), Assert.Single(sink.Points));
        var wait = await delay.NextAsync();
        Assert.Equal(TimeSpan.FromSeconds(13), wait.Duration);
        cursor.Point = new(100, 200);
        wait.Release();
        var next = await delay.NextAsync();
        Assert.Equal(new[] { new ScreenPoint(-50, 10), new ScreenPoint(-50, 10) }, sink.Points.ToArray());
        await controller.StopAsync();
        next.Release();
        Assert.Equal(2L, controller.Snapshot.ClickCount);
        Assert.Null(controller.Snapshot.Target);
        Assert.True(controller.Start(ClickSettings.Default));
        Assert.Equal(new ScreenPoint(100, 200), sink.Points.Last());
        await controller.StopAsync();
    }

    [Fact]
    public async Task InvalidSettingsNeverDispatch()
    {
        var sink = new FakeSink();
        await using var controller = Create(new FakeCursor(), sink, new ManualDelay());
        Assert.False(controller.Start(new(0, 0)));
        Assert.Empty(sink.Points);
        Assert.Equal(ClickState.Stopped, controller.Snapshot.State);
        Assert.NotNull(controller.Snapshot.Error);
    }

    [Fact]
    public async Task StartWhileRunningDoesNotProduceAnotherWorker()
    {
        var sink = new FakeSink();
        var delay = new ManualDelay();
        await using var controller = Create(new FakeCursor(), sink, delay);
        Assert.True(controller.Start(ClickSettings.Default));
        var wait = await delay.NextAsync();
        Assert.False(controller.Start(ClickSettings.Default));
        Assert.Single(sink.Points);
        await Task.WhenAll(controller.StopAsync(), controller.StopAsync());
        wait.Release();
        Assert.Single(sink.Points);
        Assert.Equal(ClickState.Stopped, controller.Snapshot.State);
    }

    [Fact]
    public async Task RapidTogglesLeaveOnlyOneWorkerAndStopCleanly()
    {
        var sink = new FakeSink();
        await using var controller = Create(new FakeCursor(), sink, new ManualDelay());
        for (var i = 0; i < 15; i++)
        {
            await controller.ToggleAsync(ClickSettings.Default);
            await controller.ToggleAsync(ClickSettings.Default);
            Assert.Equal(ClickState.Stopped, controller.Snapshot.State);
        }
        Assert.Equal(Enumerable.Repeat(new ScreenPoint(0, 0), 15), sink.Points.ToArray());
    }

    [Fact]
    public async Task FailureOnFirstClickStopsImmediately()
    {
        var sink = new FakeSink { FailAt = 1 };
        await using var controller = Create(new FakeCursor(), sink, new ManualDelay());
        Assert.False(controller.Start(ClickSettings.Default));
        Assert.Equal(ClickState.Stopped, controller.Snapshot.State);
        Assert.Equal("simulated click failure", controller.Snapshot.Error);
        Assert.Null(controller.Snapshot.Target);
    }

    [Fact]
    public async Task FailureOnLaterClickStopsWithoutRetry()
    {
        var sink = new FakeSink { FailAt = 2 };
        var delay = new ManualDelay();
        await using var controller = Create(new FakeCursor(), sink, delay);
        Assert.True(controller.Start(ClickSettings.Default));
        var wait = await delay.NextAsync();
        wait.Release();
        await sink.Failure.WaitAsync(TimeSpan.FromSeconds(5));
        // Join the worker without starting another click; failure has already occurred.
        await controller.StopAsync();
        Assert.Equal(ClickState.Stopped, controller.Snapshot.State);
        Assert.Equal("simulated click failure", controller.Snapshot.Error);
        Assert.Single(sink.Points);
    }

    [Fact]
    public async Task StopWaitsForInFlightDispatchAndThenPreventsMoreClicks()
    {
        var sink = new BlockingSink();
        var delay = new ManualDelay();
        await using var controller = new ClickController(new FakeCursor(), sink, new IntervalPolicy(new HalfRandom()), delay);
        Assert.True(controller.Start(ClickSettings.Default));
        var waiting = await delay.NextAsync();
        waiting.Release();
        try
        {
            await sink.Entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
            var stopStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var stopTask = Task.Run(async () =>
            {
                stopStarted.TrySetResult();
                await controller.StopAsync();
            });
            await stopStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.False(stopTask.IsCompleted);
            sink.Release.TrySetResult();
            await stopTask.WaitAsync(TimeSpan.FromSeconds(5));
            Assert.Equal(ClickState.Stopped, controller.Snapshot.State);
            Assert.Equal(2L, controller.Snapshot.ClickCount);
        }
        finally { sink.Release.TrySetResult(); }
    }

    [Fact]
    public async Task DisposeCancelsAndPreventsRestart()
    {
        var sink = new FakeSink();
        var delay = new ManualDelay();
        var controller = Create(new FakeCursor(), sink, delay);
        Assert.True(controller.Start(ClickSettings.Default));
        var wait = await delay.NextAsync();
        await controller.DisposeAsync();
        wait.Release();
        Assert.Single(sink.Points);
        Assert.Throws<ObjectDisposedException>(() => controller.Start(ClickSettings.Default));
    }

    [Fact]
    public async Task BlockedDispatchKeepsOneTargetAndResumesWithoutCatchUp()
    {
        var cursor = new FakeCursor { Point = new(12, 34) };
        var sink = new FakeSink { Blocked = true };
        var delay = new ManualDelay();
        await using var controller = Create(cursor, sink, delay);
        Assert.True(controller.Start(ClickSettings.Default));
        var retry = await delay.NextAsync();
        Assert.True(controller.Snapshot.WaitingForTarget);
        Assert.Equal(0, controller.Snapshot.ClickCount);
        Assert.Equal(TimeSpan.FromMilliseconds(100), retry.Duration);
        cursor.Point = new(90, 90);
        retry.Release();
        retry = await delay.NextAsync();
        Assert.Empty(sink.Points);
        sink.Blocked = false;
        retry.Release();
        var interval = await delay.NextAsync();
        Assert.Equal(TimeSpan.FromSeconds(10), interval.Duration);
        Assert.False(controller.Snapshot.WaitingForTarget);
        Assert.Equal(new ScreenPoint(12, 34), Assert.Single(sink.Points));
        sink.Blocked = true;
        interval.Release();
        retry = await delay.NextAsync();
        Assert.Equal(ClickState.Running, controller.Snapshot.State);
        Assert.True(controller.Snapshot.WaitingForTarget);
        await controller.ToggleAsync(ClickSettings.Default);
        sink.Blocked = false;
        retry.Release();
        Assert.Equal(ClickState.Stopped, controller.Snapshot.State);
        Assert.False(controller.Snapshot.WaitingForTarget);
        Assert.Equal(1, controller.Snapshot.ClickCount);
        Assert.Single(sink.Points);
    }

    private static ClickController Create(FakeCursor cursor, FakeSink sink, ManualDelay delay) =>
        new(cursor, sink, new IntervalPolicy(new HalfRandom()), delay);

    private sealed class FakeCursor : ICursorProvider
    {
        public ScreenPoint Point { get; set; }
        public ScreenPoint Capture() => Point;
    }

    private sealed class FakeSink : IClickSink
    {
        private int calls;
        private readonly TaskCompletionSource failed = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public ConcurrentQueue<ScreenPoint> Points { get; } = new();
        public int FailAt { get; init; }
        public Task Failure => failed.Task;
        public bool Blocked { get; set; }
        public bool TryClick(ScreenPoint target)
        {
            if (Blocked)
                return false;
            if (++calls == FailAt)
            {
                failed.TrySetResult();
                throw new InvalidOperationException("simulated click failure");
            }
            Points.Enqueue(target);
            return true;
        }
    }

    private sealed class BlockingSink : IClickSink
    {
        private int calls;
        public TaskCompletionSource Entered { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public bool TryClick(ScreenPoint target)
        {
            if (++calls != 2)
                return true;
            Entered.TrySetResult();
            Release.Task.WaitAsync(TimeSpan.FromSeconds(10)).GetAwaiter().GetResult();
            return true;
        }
    }

    private sealed class HalfRandom : IRandomSource
    {
        public double NextUnit() => 0.5;
    }

    private sealed class ManualDelay : IClickDelay
    {
        private readonly Channel<PendingWait> waits = Channel.CreateUnbounded<PendingWait>();
        public async Task WaitAsync(TimeSpan delay, CancellationToken cancellationToken)
        {
            var pending = new PendingWait(delay);
            await waits.Writer.WriteAsync(pending, cancellationToken);
            await pending.Completion.Task.WaitAsync(cancellationToken);
        }
        public Task<PendingWait> NextAsync() => waits.Reader.ReadAsync().AsTask().WaitAsync(TimeSpan.FromSeconds(5));
    }

    private sealed class PendingWait(TimeSpan duration)
    {
        public TimeSpan Duration { get; } = duration;
        public TaskCompletionSource Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public void Release() => Completion.TrySetResult();
    }
}
