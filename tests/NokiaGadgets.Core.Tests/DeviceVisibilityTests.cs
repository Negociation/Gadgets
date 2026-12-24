using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceVisibilityTests
{
    [Fact]
    public void Disconnected_paired_devices_stay_on_the_grid()
    {
        var devices = new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 72),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: false)
        };

        var tiles = DeviceTileFactory.Create(devices);

        Assert.Equal(2, tiles.Count);
        Assert.Contains(tiles, tile => tile.DisplayName == "Nokia BH-121" && tile.IsConnected && tile.BatteryPercent == 72);
        Assert.Contains(tiles, tile => tile.HardwareName == "Treasure Tag" && !tile.IsConnected && tile.BatteryPercent == null);
    }

    [Fact]
    public void Removed_devices_leave_the_grid()
    {
        var devices = new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true)
        };

        var visible = DeviceVisibility.ExcludeRemoved(devices, new[] { "AA:AA:AA:AA:AA:01" });
        var tiles = DeviceTileFactory.Create(visible);

        Assert.Single(tiles);
        Assert.Equal("Nokia BH-121", tiles[0].DisplayName);
    }
}
