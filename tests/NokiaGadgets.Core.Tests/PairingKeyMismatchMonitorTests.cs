using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class PairingKeyMismatchMonitorTests
{
    [Fact]
    public void Stable_connection_is_not_treated_as_a_key_mismatch()
    {
        var monitor = new PairingKeyMismatchMonitor();
        var start = new DateTime(2026, 12, 21, 16, 0, 0, DateTimeKind.Utc);

        Assert.False(monitor.Inspect(isConnected: true, start));
        Assert.False(monitor.Inspect(isConnected: true, start.AddSeconds(5)));
    }

    [Fact]
    public void Two_quick_connect_flaps_that_end_disconnected_are_a_key_mismatch()
    {
        var monitor = new PairingKeyMismatchMonitor();
        var start = new DateTime(2026, 12, 21, 16, 0, 0, DateTimeKind.Utc);

        Assert.False(monitor.Inspect(isConnected: true, start));
        Assert.False(monitor.Inspect(isConnected: false, start.AddSeconds(1)));
        Assert.False(monitor.Inspect(isConnected: true, start.AddSeconds(2)));
        Assert.True(monitor.Inspect(isConnected: false, start.AddSeconds(3)));
    }

    [Fact]
    public void Slow_disconnects_are_not_treated_as_a_key_mismatch()
    {
        var monitor = new PairingKeyMismatchMonitor();
        var start = new DateTime(2026, 12, 21, 16, 0, 0, DateTimeKind.Utc);

        Assert.False(monitor.Inspect(isConnected: true, start));
        Assert.False(monitor.Inspect(isConnected: false, start.AddSeconds(5)));
        Assert.False(monitor.Inspect(isConnected: true, start.AddSeconds(12)));
        Assert.False(monitor.Inspect(isConnected: false, start.AddSeconds(20)));
    }

    [Fact]
    public void Only_tag_kinds_watch_for_a_pairing_key_mismatch()
    {
        Assert.True(PairingErrorTutorial.WatchesKeyMismatch(AccessoryKind.TreasureTag));
        Assert.True(PairingErrorTutorial.WatchesKeyMismatch(AccessoryKind.TreasureTagMini));
        Assert.True(PairingErrorTutorial.WatchesKeyMismatch(AccessoryKind.Valora));
        Assert.False(PairingErrorTutorial.WatchesKeyMismatch(AccessoryKind.WirelessCharger));
        Assert.False(PairingErrorTutorial.WatchesKeyMismatch(AccessoryKind.Bh121));
    }
}
