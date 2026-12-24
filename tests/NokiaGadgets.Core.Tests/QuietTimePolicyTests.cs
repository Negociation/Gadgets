using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class QuietTimePolicyTests
{
    [Fact]
    public void Disabled_quiet_time_never_silences()
    {
        Assert.False(QuietTimePolicy.ShouldSilence(
            enabled: false,
            now: new DateTime(2026, 12, 24, 23, 0, 0),
            start: new TimeSpan(22, 0, 0),
            end: new TimeSpan(7, 0, 0)));
    }

    [Fact]
    public void Overnight_window_silences_inside_and_allows_outside()
    {
        var start = new TimeSpan(22, 0, 0);
        var end = new TimeSpan(7, 0, 0);

        Assert.True(QuietTimePolicy.ShouldSilence(true, new DateTime(2026, 12, 24, 23, 15, 0), start, end));
        Assert.True(QuietTimePolicy.ShouldSilence(true, new DateTime(2026, 12, 25, 6, 59, 0), start, end));
        Assert.False(QuietTimePolicy.ShouldSilence(true, new DateTime(2026, 12, 24, 12, 0, 0), start, end));
        Assert.False(QuietTimePolicy.ShouldSilence(true, new DateTime(2026, 12, 25, 7, 1, 0), start, end));
    }

    [Fact]
    public void Same_day_window_silences_only_between_start_and_end()
    {
        var start = new TimeSpan(13, 0, 0);
        var end = new TimeSpan(14, 30, 0);

        Assert.True(QuietTimePolicy.ShouldSilence(true, new DateTime(2026, 12, 24, 13, 0, 0), start, end));
        Assert.True(QuietTimePolicy.ShouldSilence(true, new DateTime(2026, 12, 24, 14, 30, 0), start, end));
        Assert.False(QuietTimePolicy.ShouldSilence(true, new DateTime(2026, 12, 24, 12, 59, 0), start, end));
        Assert.False(QuietTimePolicy.ShouldSilence(true, new DateTime(2026, 12, 24, 14, 31, 0), start, end));
    }
}
