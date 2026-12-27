using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryGattBatteryPolicyTests
{
    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Selects_standard_gatt_battery_query(bool monitorOwnsTreasure, bool expected)
    {
        Assert.Equal(expected, AccessoryGattBatteryPolicy.ShouldQuery(monitorOwnsTreasure));
    }

    [Theory]
    [InlineData("Nokia BH-121", false)]
    [InlineData("Nokia MD-12", false)]
    [InlineData("Nokia BH-907", false)]
    [InlineData("Nokia BH-940", false)]
    [InlineData("Nokia BH-222", false)]
    [InlineData("Treasure Tag", false)]
    [InlineData("Nokia Treasure Tag Mini", false)]
    [InlineData("Treasure Tag Plus", false)]
    [InlineData("Nokia DT-903", false)]
    [InlineData("Edifier W820BT", true)]
    [InlineData("JBL Flip 5", true)]
    [InlineData("Surface Arc Mouse", true)]
    [InlineData("Unknown headset", true)]
    public void Generic_battery_excludes_mapped_nokia_devices(string name, bool expected)
    {
        var device = ConnectedDevice.Create("60:F4:3A:B4:9A:6F", name, true);

        Assert.Equal(expected, AccessoryGattBatteryPolicy.UsesGenericBattery(device));
    }

    [Theory]
    [InlineData("AUDIO:35524175C48927FF")]
    [InlineData("NFC:000000000910")]
    public void Generic_battery_excludes_non_bluetooth_devices(string address)
    {
        Assert.False(AccessoryGattBatteryPolicy.UsesGenericBattery(ConnectedDevice.Create(address, "Device", true)));
    }
}
