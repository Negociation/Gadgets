using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagBatteryLevelTests : IDisposable
{
    private readonly string _databasePath;

    public TreasureTagBatteryLevelTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-tag-battery-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public void Connected_treasure_tag_reporting_zero_is_treated_as_full()
    {
        var device = ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", isConnected: true, batteryPercent: 0);

        Assert.Equal(100, device.BatteryPercent);
    }

    [Fact]
    public void Connected_treasure_tag_mini_reporting_zero_is_treated_as_full()
    {
        var device = ConnectedDevice.Create("90:59:AF:15:11:C0", "Nokia Treasure Tag Mini", isConnected: true, batteryPercent: 0);

        Assert.Equal(100, device.BatteryPercent);
    }

    [Fact]
    public void Connected_treasure_tag_keeps_a_real_percent()
    {
        var device = ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", isConnected: true, batteryPercent: 64);

        Assert.Equal(64, device.BatteryPercent);
    }

    [Fact]
    public void Headset_reporting_zero_stays_zero()
    {
        var device = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 0);

        Assert.Equal(0, device.BatteryPercent);
    }

    [Fact]
    public void Treasure_tag_plus_reporting_zero_stays_zero()
    {
        var device = ConnectedDevice.Create("90:59:AF:15:11:C1", "Treasure Tag Plus", isConnected: true, batteryPercent: 0);

        Assert.Equal(0, device.BatteryPercent);
    }

    [Fact]
    public void Disconnected_treasure_tag_does_not_invent_a_percent()
    {
        var device = ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", isConnected: false, batteryPercent: 0);

        Assert.Equal(0, device.BatteryPercent);
    }

    [Fact]
    public async Task Refresh_stores_the_real_treasure_tag_battery_as_full_when_the_tag_reports_zero()
    {
        var scanner = new FakeBluetoothScanner(new[]
        {
            ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", isConnected: true, batteryPercent: 0),
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 72)
        });
        var store = new SqliteDeviceStore(_databasePath);
        var catalog = new DeviceCatalogService(scanner, store);

        var tiles = await catalog.RefreshAsync();
        var stored = await store.LoadAsync();

        Assert.DoesNotContain(tiles, tile => tile.BluetoothAddress == "AA:AA:AA:AA:AA:01");
        Assert.Contains(tiles, tile => tile.BluetoothAddress == "90:59:AF:15:11:BF" && tile.BatteryPercent == 100);
        Assert.Contains(stored, device => device.BluetoothAddress == "90:59:AF:15:11:BF" && device.BatteryPercent == 100);
        Assert.Contains(tiles, tile => tile.BluetoothAddress == "F0:65:DD:8F:EE:F5" && tile.BatteryPercent == 72);
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
        catch (IOException)
        {
        }
    }

    private sealed class FakeBluetoothScanner : IBluetoothScanner
    {
        private readonly IReadOnlyList<ConnectedDevice> _devices;

        public FakeBluetoothScanner(IReadOnlyList<ConnectedDevice> devices)
        {
            _devices = devices;
        }

        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync()
        {
            return Task.FromResult(_devices);
        }
    }
}
