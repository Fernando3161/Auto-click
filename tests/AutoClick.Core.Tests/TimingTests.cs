using System.Globalization;
using AutoClick.Core;
using Xunit;

namespace AutoClick.Core.Tests;

public sealed class TimingTests
{
    [Theory]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    public void PeriodParsingIgnoresCulture(string cultureName)
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo(cultureName);
            Assert.True(ClickSettings.TryParse("10.5", "5", out var settings, out _));
            Assert.Equal(10.5m, settings.BaseSeconds);
            Assert.Equal(15.5m, settings.MaximumSeconds);
        }
        finally { CultureInfo.CurrentCulture = previous; }
    }

    [Theory]
    [InlineData("", "0")]
    [InlineData("10,5", "0")]
    [InlineData("NaN", "0")]
    [InlineData("Infinity", "0")]
    [InlineData("1e2", "0")]
    [InlineData("-1", "0")]
    [InlineData("0.09", "0")]
    [InlineData("1", "-1")]
    [InlineData("86400", "0.1")]
    [InlineData("999999999999999999999999999999999999999999", "0")]
    public void RejectsInvalidInput(string first, string second)
    {
        Assert.False(ClickSettings.TryParse(first, second, out _, out var error));
        Assert.NotEmpty(error);
    }

    [Theory]
    [InlineData("0.1", "0")]
    [InlineData("86400", "0")]
    [InlineData("1", "86399")]
    public void AcceptsBoundaries(string first, string second) =>
        Assert.True(ClickSettings.TryParse(first, second, out _, out _));

    [Fact]
    public void DelaySamplesAreFreshAndBounded()
    {
        var random = new QueueRandom(0, 0.5, Math.BitDecrement(1.0));
        var policy = new IntervalPolicy(random);
        var settings = new ClickSettings(10.5m, 5m);
        Assert.Equal(TimeSpan.FromSeconds(10.5), policy.Next(settings));
        Assert.Equal(TimeSpan.FromSeconds(13), policy.Next(settings));
        Assert.InRange(policy.Next(settings), TimeSpan.FromSeconds(15.499), TimeSpan.FromSeconds(15.5));
        Assert.Equal(3, random.Calls);
    }

    [Fact]
    public void ZeroJitterDoesNotConsumeRandom()
    {
        var random = new QueueRandom();
        Assert.Equal(TimeSpan.FromSeconds(10.5), new IntervalPolicy(random).Next(new(10.5m, 0)));
        Assert.Equal(0, random.Calls);
    }

    [Fact]
    public void SeededDistributionIsBoundedAndMeanNearMidpoint()
    {
        var policy = new IntervalPolicy(new SeededRandom());
        var values = Enumerable.Range(0, 10000).Select(_ => policy.Next(new(10.5m, 5m)).TotalSeconds).ToArray();
        Assert.All(values, value => Assert.InRange(value, 10.5, 15.5));
        Assert.InRange(values.Average(), 12.9, 13.1);
    }

    private sealed class QueueRandom(params double[] values) : IRandomSource
    {
        private readonly Queue<double> queue = new(values);
        public int Calls { get; private set; }
        public double NextUnit() { Calls++; return queue.Dequeue(); }
    }

    private sealed class SeededRandom : IRandomSource
    {
        private readonly Random random = new(42);
        public double NextUnit() => random.NextDouble();
    }
}
