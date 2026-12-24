using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class BluetoothRadioOffListingTests : IDisposable
{
    private readonly string _databasePath;

    public BluetoothRadioOffListingTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-radio-off-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public void Bluetooth_accessories_become_disconnected_when_the_radio_is_off()
    {
        var headset = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 80);

        var updated = BluetoothRadioOffListing.Apply(headset);

        Assert.False(updated.IsConnected);
        Assert.Null(updated.BatteryPercent);
    }

    [Fact]
    public void Wired_and_nfc_accessories_keep_their_connection_when_bluetooth_is_off()
    {
        var wired = ConnectedDevice.Create(
            GenericAudioDiscovery.WiredIdentity("speakers"),
            "Alto-falantes",
            isConnected: true,
            audioLink: AudioLink.Wired);
        var nfc = ConnectedDevice.Create("NFC:DT-910", "Nokia DT-910", isConnected: true);

        Assert.True(BluetoothRadioOffListing.Apply(wired).IsConnected);
        Assert.True(BluetoothRadioOffListing.Apply(nfc).IsConnected);
    }

    [Fact]
    public async Task Radio_off_listing_marks_stored_bluetooth_devices_disconnected_without_scanning()
    {
        var scanner = new CountingBluetoothScanner(new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 80)
        });
        var store = new SqliteDeviceStore(_databasePath);
        var catalog = new DeviceCatalogService(scanner, store);
        await catalog.RefreshAsync();
        scanner.ScanCount = 0;

        var tiles = await catalog.MarkBluetoothDisconnectedAsync();
        var stored = await store.LoadAsync();

        Assert.Equal(0, scanner.ScanCount);
        Assert.False(Assert.Single(tiles).IsConnected);
        Assert.False(Assert.Single(stored).IsConnected);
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

    private sealed class CountingBluetoothScanner : IBluetoothScanner
    {
        private readonly IReadOnlyList<ConnectedDevice> _devices;

        public CountingBluetoothScanner(IReadOnlyList<ConnectedDevice> devices) => _devices = devices;

        public int ScanCount { get; set; }

        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync()
        {
            ScanCount++;
            return Task.FromResult(_devices);
        }
    }
}
