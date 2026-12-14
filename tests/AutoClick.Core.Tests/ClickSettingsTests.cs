using AutoClick.Core;
using Xunit;

namespace AutoClick.Core.Tests;

public sealed class ClickSettingsTests
{
    [Fact]
    public void DefaultIntervalsMatchApprovedProductScope()
    {
        Assert.Equal(10m, ClickSettings.Default.BaseSeconds);
        Assert.Equal(0m, ClickSettings.Default.RandomSeconds);
    }

    [Fact]
    public void RecordPreservesFractionalSecondValues()
    {
        var settings = new ClickSettings(10.5m, 5.25m);
        Assert.Equal(10.5m, settings.BaseSeconds);
        Assert.Equal(5.25m, settings.RandomSeconds);
        Assert.Equal(10m, ClickSettings.Default.BaseSeconds);
    }
}
