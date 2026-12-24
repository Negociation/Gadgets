using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NotificationPresenceTrackerTests
{
    [Fact]
    public void First_snapshot_only_primes_existing_toasts()
    {
        var tracker = new NotificationPresenceTracker();

        var change = tracker.Observe(new uint[] { 10, 11 });

        Assert.Empty(change.Started);
        Assert.Empty(change.Ended);
    }

    [Fact]
    public void Later_snapshots_report_new_and_removed_toasts()
    {
        var tracker = new NotificationPresenceTracker();
        tracker.Observe(new uint[] { 10 });

        var started = tracker.Observe(new uint[] { 10, 12 });
        var ended = tracker.Observe(new uint[] { 12 });

        Assert.Equal(new uint[] { 12 }, started.Started);
        Assert.Empty(started.Ended);
        Assert.Empty(ended.Started);
        Assert.Equal(new uint[] { 10 }, ended.Ended);
    }
}
