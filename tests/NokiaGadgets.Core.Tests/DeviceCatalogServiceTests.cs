using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceCatalogServiceTests : IDisposable
{
    private readonly string _databasePath;

    public DeviceCatalogServiceTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-catalog-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Refresh_persists_connected_devices_and_creates_one_tile_per_address()
    {
        var scanner = new FakeBluetoothScanner(new[]
        {
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:02", "Treasure Tag", isConnected: true),
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true)
        });
        var store = new SqliteDeviceStore(_databasePath);
        var catalog = new DeviceCatalogService(scanner, store);

        var tiles = await catalog.RefreshAsync();
        var stored = await store.LoadAsync();
        var bh121 = await catalog.FindAsync("f065dd8feef5");

        Assert.Equal(3, tiles.Count);
        Assert.Equal(3, stored.Count);
        Assert.NotNull(bh121);
        Assert.Equal("Nokia BH-121", bh121!.Name);
        Assert.Contains(tiles, tile => tile.BluetoothAddress == "AA:AA:AA:AA:AA:01" && tile.IconKey == "treasure-tag");
        Assert.Contains(tiles, tile => tile.BluetoothAddress == "AA:AA:AA:AA:AA:02" && tile.IconKey == "treasure-tag");
        Assert.Contains(tiles, tile => tile.BluetoothAddress == "F0:65:DD:8F:EE:F5" && tile.IconKey == "guru");
    }

    [Fact]
    public async Task LoadListing_returns_sqlite_tiles_without_scanning_bluetooth()
    {
        var scanner = new CountingBluetoothScanner(new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 40)
        });
        var store = new SqliteDeviceStore(_databasePath);
        var catalog = new DeviceCatalogService(scanner, store);
        await catalog.RefreshAsync();
        scanner.ScanCount = 0;

        var tiles = await catalog.LoadListingAsync();

        Assert.Equal(0, scanner.ScanCount);
        Assert.Single(tiles);
        Assert.Equal("F0:65:DD:8F:EE:F5", tiles[0].BluetoothAddress);
        Assert.Equal("guru", tiles[0].IconKey);
        Assert.True(tiles[0].IsConnected);
        Assert.Equal(40, tiles[0].BatteryPercent);
    }

    [Fact]
    public async Task LoadListing_excludes_hidden_devices_without_scanning()
    {
        var scanner = new CountingBluetoothScanner(new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true)
        });
        var store = new SqliteDeviceStore(_databasePath);
        var catalog = new DeviceCatalogService(scanner, store);
        await catalog.RefreshAsync();
        await catalog.HideAsync("AA:AA:AA:AA:AA:01");
        scanner.ScanCount = 0;

        var tiles = await catalog.LoadListingAsync();

        Assert.Equal(0, scanner.ScanCount);
        Assert.Single(tiles);
        Assert.Equal("F0:65:DD:8F:EE:F5", tiles[0].BluetoothAddress);
    }

    [Fact]
    public async Task LoadListing_includes_saved_nfc_accessories_without_scanning()
    {
        var scanner = new CountingBluetoothScanner(new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true)
        });
        var store = new SqliteDeviceStore(_databasePath);
        await store.SaveNfcAccessoryAsync(new NfcAccessory("000000000910", "dt910", "Nokia DT-910", AccessoryKind.Dt910));
        var catalog = new DeviceCatalogService(scanner, store);
        await catalog.RefreshAsync();
        scanner.ScanCount = 0;

        var tiles = await catalog.LoadListingAsync();

        Assert.Equal(0, scanner.ScanCount);
        Assert.Equal(2, tiles.Count);
        Assert.Contains(tiles, tile => tile.BluetoothAddress == "NFC:000000000910" && tile.IconKey == "dt910");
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

    private sealed class CountingBluetoothScanner : IBluetoothScanner
    {
        private readonly IReadOnlyList<ConnectedDevice> _devices;

        public CountingBluetoothScanner(IReadOnlyList<ConnectedDevice> devices)
        {
            _devices = devices;
        }

        public int ScanCount { get; set; }

        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync()
        {
            ScanCount++;
            return Task.FromResult(_devices);
        }
    }
}
