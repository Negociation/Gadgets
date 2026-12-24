using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class NfcAccessoryStoreTests : IDisposable
{
    private readonly string _databasePath;

    public NfcAccessoryStoreTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-nfc-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Bluetooth_refresh_does_not_erase_saved_nfc_accessories()
    {
        var store = new SqliteDeviceStore(_databasePath);
        await store.SaveNfcAccessoryAsync(new NfcAccessory("067709624219", "dt910", "Nokia DT-910", AccessoryKind.Dt910));
        await store.SaveAsync(new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true)
        });

        var bluetooth = await store.LoadAsync();
        var nfc = await store.LoadNfcAccessoriesAsync();

        Assert.Single(bluetooth);
        var accessory = Assert.Single(nfc);
        Assert.Equal("067709624219", accessory.SerialNumber);
        Assert.Equal("dt910", accessory.ProductCode);
        Assert.Equal(AccessoryKind.Dt910, accessory.Kind);
        Assert.Equal("NFC:067709624219", accessory.DeviceId);
    }

    [Fact]
    public async Task Saving_the_same_serial_updates_the_existing_nfc_accessory()
    {
        var store = new SqliteDeviceStore(_databasePath);
        await store.SaveNfcAccessoryAsync(new NfcAccessory("067709624219", "dt910", "Nokia DT-910", AccessoryKind.Dt910));
        await store.SaveNfcAccessoryAsync(new NfcAccessory("067709624219", "dt910", "Nokia DT-910", AccessoryKind.Dt910));

        Assert.Single(await store.LoadNfcAccessoriesAsync());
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
}
