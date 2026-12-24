using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class NfcCatalogMergeTests : IDisposable
{
    private readonly string _databasePath;

    public NfcCatalogMergeTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-nfc-catalog-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Refresh_lists_saved_dt910_beside_bluetooth_devices()
    {
        var store = new SqliteDeviceStore(_databasePath);
        await store.SaveNfcAccessoryAsync(new NfcAccessory("000000000910", "dt910", "Nokia DT-910", AccessoryKind.Dt910));
        var catalog = new DeviceCatalogService(
            new FakeBluetoothScanner(new[]
            {
                ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true)
            }),
            store);

        var tiles = await catalog.RefreshAsync();
        var stored = await catalog.LoadStoredDevicesAsync();
        var dt910 = await catalog.FindAsync("NFC:000000000910");

        Assert.Equal(2, tiles.Count);
        Assert.Contains(tiles, tile => tile.IconKey == "dt910" && tile.BluetoothAddress == "NFC:000000000910");
        Assert.Contains(stored, device => device.BluetoothAddress == "NFC:000000000910" && device.Name == "Nokia DT-910");
        Assert.NotNull(dt910);
        Assert.Equal("Nokia DT-910", dt910!.Name);
    }

    [Fact]
    public void Dt910_page_lists_the_nfc_serial_number()
    {
        var page = DevicePageFactory.Create("NFC:000000000910", "Nokia DT-910", isConnected: true);

        Assert.Equal("000000000910", page.SerialNumber);
        Assert.Equal("dt910", page.IconKey);
        Assert.DoesNotContain(page.Options, option => option.ActionKind == DeviceOptionActionKind.InlineConnect);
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
