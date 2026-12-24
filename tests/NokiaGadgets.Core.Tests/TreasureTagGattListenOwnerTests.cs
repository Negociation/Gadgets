using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagGattListenOwnerTests
{
    [Fact]
    public void Live_monitor_owns_the_treasure_tag_gatt_listen()
    {
        Assert.False(TreasureTagGattListenOwner.ShouldUwpListen(monitorAlive: true));
        Assert.True(TreasureTagGattListenOwner.MonitorOwnsListen(monitorAlive: true));
    }

    [Fact]
    public void Uwp_listens_only_when_the_monitor_is_not_running()
    {
        Assert.True(TreasureTagGattListenOwner.ShouldUwpListen(monitorAlive: false));
        Assert.False(TreasureTagGattListenOwner.MonitorOwnsListen(monitorAlive: false));
    }

    [Fact]
    public void Heartbeat_is_alive_only_inside_the_stale_window()
    {
        var now = new DateTime(2026, 12, 22, 12, 0, 0, DateTimeKind.Utc);
        Assert.True(MonitorHeartbeat.IsAlive(now.AddSeconds(-3), now));
        Assert.False(MonitorHeartbeat.IsAlive(now.AddSeconds(-20), now));
        Assert.False(MonitorHeartbeat.IsAlive(null, now));
    }
}
