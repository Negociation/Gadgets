using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class ClassicBatteryRfcommTests
{
    [Theory]
    [InlineData("Nokia BH-121", "00005657-0000-1000-8000-0002EE000001")]
    [InlineData("Nokia BH-907", "00008806-0000-1000-8000-0002EE000001")]
    [InlineData("Nokia MD-12", "00009007-0000-1000-8000-0002EE000001")]
    [InlineData("Nokia BH-222", "00009003-0000-1000-8000-0002EE000001")]
    [InlineData("Nokia BH-940", "00009001-0000-1000-8000-0002EE000001")]
    [InlineData("JBL PlayUp", "00009001-0000-1000-8000-0002EE000001")]
    [InlineData("JBL PowerUp", "00009002-0000-1000-8000-0002EE000001")]
    public void Named_nokia_classics_prefer_the_device_hub_vendor_uuid(string name, string uuid)
    {
        var ids = ClassicBatteryRfcomm.ServiceIdsFor(name);

        Assert.Equal(Guid.Parse(uuid), ids[0]);
        Assert.Contains(NokiaUuids.SerialPort, ids);
    }

    [Fact]
    public void Unknown_classic_tries_serial_then_the_nokia_vendor_uuids()
    {
        var ids = ClassicBatteryRfcomm.ServiceIdsFor("JBL Flip 3");

        Assert.Equal(NokiaUuids.SerialPort, ids[0]);
        Assert.Contains(NokiaUuids.ReactionRfcomm, ids);
        Assert.Contains(NokiaUuids.AngelRfcomm, ids);
        Assert.Contains(NokiaUuids.Md12Rfcomm, ids);
        Assert.Contains(NokiaUuids.Bh222Rfcomm, ids);
        Assert.Contains(NokiaUuids.PlayUpRfcomm, ids);
        Assert.Contains(NokiaUuids.PowerUpRfcomm, ids);
    }

    [Fact]
    public void Treasure_tag_stays_on_gatt_and_does_not_open_classic_rfcomm()
    {
        var device = ConnectedDevice.Create("AA:BB:CC:DD:EE:01", "Treasure Tag", isConnected: true);

        Assert.False(ClassicBatteryRfcomm.ShouldQuery(device));
    }

    [Fact]
    public void Bh121_without_oem_battery_is_queried_over_classic_rfcomm()
    {
        var device = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true);

        Assert.True(ClassicBatteryRfcomm.ShouldQuery(device));
    }

    [Fact]
    public void Advertised_vendor_service_matches_the_same_16_bit_id_on_either_uuid_base()
    {
        var nokiaBase = Guid.Parse("00005657-0000-1000-8000-0002EE000001");
        var bluetoothBase = Guid.Parse("00005657-0000-1000-8000-00805F9B34FB");

        Assert.True(ClassicBatteryRfcomm.MatchesAdvertisedService(nokiaBase, nokiaBase));
        Assert.True(ClassicBatteryRfcomm.MatchesAdvertisedService(nokiaBase, bluetoothBase));
        Assert.False(ClassicBatteryRfcomm.MatchesAdvertisedService(nokiaBase, NokiaUuids.SerialPort));
    }

    [Fact]
    public void Vendor_rfcomm_ids_include_the_device_hub_nokia_base_uuids()
    {
        Assert.Contains(NokiaUuids.ReactionRfcomm, ClassicBatteryRfcomm.VendorServiceIds);
        Assert.Contains(NokiaUuids.AngelRfcomm, ClassicBatteryRfcomm.VendorServiceIds);
        Assert.Contains(NokiaUuids.Md12Rfcomm, ClassicBatteryRfcomm.VendorServiceIds);
        Assert.Contains(NokiaUuids.Bh222Rfcomm, ClassicBatteryRfcomm.VendorServiceIds);
        Assert.Contains(NokiaUuids.PlayUpRfcomm, ClassicBatteryRfcomm.VendorServiceIds);
        Assert.Contains(NokiaUuids.PowerUpRfcomm, ClassicBatteryRfcomm.VendorServiceIds);
        Assert.Equal(6, ClassicBatteryRfcomm.VendorServiceIds.Count);
    }
}
