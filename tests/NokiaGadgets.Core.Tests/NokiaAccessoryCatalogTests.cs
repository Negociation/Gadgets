using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class NokiaAccessoryCatalogTests
{
    [Theory]
    [InlineData("Nokia BH-121", AccessoryKind.Bh121, AccessoryTransport.ClassicRfcomm, "guru")]
    [InlineData("BH-121", AccessoryKind.Bh121, AccessoryTransport.ClassicRfcomm, "guru")]
    [InlineData("Nokia MD-12", AccessoryKind.Md12, AccessoryTransport.ClassicRfcomm, "md12")]
    [InlineData("Nokia BH-907", AccessoryKind.Bh907, AccessoryTransport.ClassicRfcomm, "kuikka")]
    [InlineData("JBL PlayUp", AccessoryKind.JblPlayUp, AccessoryTransport.ClassicRfcomm, "jbl-playup")]
    [InlineData("Nokia BH-222", AccessoryKind.Bh222, AccessoryTransport.ClassicRfcomm, "angel")]
    [InlineData("Purity", AccessoryKind.Bh940, AccessoryTransport.ClassicRfcomm, "peltori")]
    [InlineData("Nokia BH-940", AccessoryKind.Bh940, AccessoryTransport.ClassicRfcomm, "peltori")]
    [InlineData("JBL PowerUp", AccessoryKind.JblPowerUp, AccessoryTransport.ClassicRfcomm, "jbl-powerup")]
    [InlineData("EDIFIER W820BT", AccessoryKind.W820Bt, AccessoryTransport.ClassicRfcomm, "w820bt")]
    [InlineData("W820BT", AccessoryKind.W820Bt, AccessoryTransport.ClassicRfcomm, "w820bt")]
    [InlineData("W820-BT", AccessoryKind.W820Bt, AccessoryTransport.ClassicRfcomm, "w820bt")]
    [InlineData("Treasure Tag", AccessoryKind.TreasureTag, AccessoryTransport.BleGatt, "treasure-tag")]
    [InlineData("Nokia Treasure Tag Mini", AccessoryKind.TreasureTagMini, AccessoryTransport.BleGatt, "treasure-tag-mini")]
    [InlineData("Treasure Tag Plus", AccessoryKind.Valora, AccessoryTransport.BleGatt, "valora")]
    [InlineData("Wireless Charger", AccessoryKind.WirelessCharger, AccessoryTransport.BleGatt, "myrsky")]
    [InlineData("DT-903", AccessoryKind.WirelessCharger, AccessoryTransport.BleGatt, "myrsky")]
    [InlineData("Nokia DT-903", AccessoryKind.WirelessCharger, AccessoryTransport.BleGatt, "myrsky")]
    [InlineData("Surface Slim Pen 2", AccessoryKind.SurfaceSlimPen2, AccessoryTransport.BleGatt, "slim-pen-2")]
    [InlineData("Slim Pen 2", AccessoryKind.SurfaceSlimPen2, AccessoryTransport.BleGatt, "slim-pen-2")]
    [InlineData("Surface Slim Pen", AccessoryKind.SurfaceSlimPen, AccessoryTransport.BleGatt, "slim-pen")]
    [InlineData("Surface Pen", AccessoryKind.SurfacePen, AccessoryTransport.ClassicRfcomm, "slim-pen-2")]
    [InlineData("Surface Pen 2", AccessoryKind.SurfacePen, AccessoryTransport.ClassicRfcomm, "slim-pen-2")]
    [InlineData("Surface Hub 2 Pen", AccessoryKind.SurfaceHub2Pen, AccessoryTransport.ClassicRfcomm, "slim-pen-2")]
    [InlineData("Surface Arc Mouse", AccessoryKind.SurfaceArcMouse, AccessoryTransport.BleGatt, "generic-bluetooth")]
    [InlineData("Surface Precision Mouse", AccessoryKind.SurfacePrecisionMouse, AccessoryTransport.BleGatt, "generic-bluetooth")]
    [InlineData("Surface Mobile Mouse", AccessoryKind.SurfaceMobileMouse, AccessoryTransport.BleGatt, "generic-bluetooth")]
    [InlineData("Surface Mouse", AccessoryKind.SurfaceMouse, AccessoryTransport.BleGatt, "generic-bluetooth")]
    [InlineData("Surface Keyboard", AccessoryKind.SurfaceKeyboard, AccessoryTransport.BleGatt, "generic-bluetooth")]
    [InlineData("Surface Ergonomic Keyboard", AccessoryKind.SurfaceErgonomicKeyboard, AccessoryTransport.BleGatt, "generic-bluetooth")]
    [InlineData("Surface Keyboard with Fingerprint", AccessoryKind.SurfaceKeyboardFingerprint, AccessoryTransport.BleGatt, "generic-bluetooth")]
    public void Resolves_known_nokia_product(string name, AccessoryKind kind, AccessoryTransport transport, string iconKey)
    {
        var profile = NokiaAccessoryCatalog.Resolve(name);

        Assert.Equal(kind, profile.Kind);
        Assert.Equal(transport, profile.Transport);
        Assert.Equal(iconKey, profile.IconKey);
        Assert.False(string.IsNullOrWhiteSpace(profile.DisplayName));
    }

    [Fact]
    public void Bh121_classic_profile_keeps_serial_and_reaction_rfcomm()
    {
        var profile = NokiaAccessoryCatalog.Resolve("Nokia BH-121");

        Assert.Contains(profile.RfcommServices, item => item.Uuid == NokiaUuids.SerialPort && item.Role == "CSR GAIA");
        Assert.Contains(profile.RfcommServices, item => item.Uuid == NokiaUuids.ReactionRfcomm && item.Role == "Reaction");
        Assert.Contains(profile.SdpDetectUuids, uuid => uuid == NokiaUuids.Bh121Detect);
        Assert.Empty(profile.GattServices);
    }

    [Fact]
    public void Treasure_tag_profile_lists_device_hub_gatt_map()
    {
        var profile = NokiaAccessoryCatalog.Resolve("Treasure Tag");

        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.ImmediateAlert && item.Role == "Immediate Alert");
        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.LinkLoss && item.Role == "Link Loss");
        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.TxPower && item.Role == "Tx Power");
        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.NokiaConfig && item.Role == "Nokia Config");
        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.Battery && item.Role == "Battery");
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.AlertLevel);
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.KeyPress);
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.BatteryLevel);
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.BatteryPowerState);
    }

    [Fact]
    public void Wireless_charger_profile_lists_myrsky_gatt_map()
    {
        var profile = NokiaAccessoryCatalog.Resolve("Wireless Charger");

        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.MyrskyService);
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.MyrskyProductId);
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.MyrskyBatteryLow);
    }

    [Fact]
    public void W820bt_classic_profile_maps_audio_without_gatt_or_gaia()
    {
        var profile = NokiaAccessoryCatalog.Resolve("EDIFIER W820BT");

        Assert.Equal("Edifier W820BT", profile.DisplayName);
        Assert.Contains(profile.RfcommServices, item => item.Uuid == NokiaUuids.HandsFree && item.Role == "Hands-Free");
        Assert.Contains(profile.RfcommServices, item => item.Uuid == NokiaUuids.Headset && item.Role == "Headset");
        Assert.DoesNotContain(profile.RfcommServices, item => item.Uuid == NokiaUuids.SerialPort);
        Assert.Empty(profile.GattServices);
        Assert.Empty(profile.SdpDetectUuids);
    }

    [Fact]
    public void Surface_slim_pen_2_profile_lists_standard_gatt_battery()
    {
        var profile = NokiaAccessoryCatalog.Resolve("Surface Slim Pen 2");

        Assert.Equal("Surface Slim Pen 2", profile.DisplayName);
        AssertSurfaceBleGatt(profile);
    }

    [Theory]
    [InlineData("Surface Slim Pen")]
    [InlineData("Surface Arc Mouse")]
    [InlineData("Surface Precision Mouse")]
    [InlineData("Surface Mobile Mouse")]
    [InlineData("Surface Mouse")]
    [InlineData("Surface Keyboard")]
    [InlineData("Surface Ergonomic Keyboard")]
    [InlineData("Surface Keyboard with Fingerprint")]
    public void Other_surface_ble_devices_reuse_the_pen_2_gatt_map(string name)
    {
        AssertSurfaceBleGatt(NokiaAccessoryCatalog.Resolve(name));
    }

    [Theory]
    [InlineData("Surface Pen")]
    [InlineData("Surface Hub 2 Pen")]
    public void Classic_surface_pens_have_no_gatt_map(string name)
    {
        var profile = NokiaAccessoryCatalog.Resolve(name);

        Assert.Equal(AccessoryTransport.ClassicRfcomm, profile.Transport);
        Assert.Empty(profile.GattServices);
        Assert.Empty(profile.GattCharacteristics);
    }

    private static void AssertSurfaceBleGatt(AccessoryProfile profile)
    {
        Assert.Equal(AccessoryTransport.BleGatt, profile.Transport);
        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.Battery && item.Role == "Battery");
        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.DeviceInformation && item.Role == "Device Information");
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.BatteryLevel && item.Role == "Battery Level");
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.SerialNumber && item.Role == "Serial Number");
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.FirmwareRevision && item.Role == "Firmware Revision");
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.SoftwareRevision && item.Role == "Software Revision");
        Assert.Empty(profile.RfcommServices);
    }

    [Fact]
    public void Unknown_name_falls_back_to_generic_bluetooth()
    {
        var profile = NokiaAccessoryCatalog.Resolve("Contoso Headset");

        Assert.Equal(AccessoryKind.Unknown, profile.Kind);
        Assert.Equal("generic-bluetooth", profile.IconKey);
    }

    [Fact]
    public void Unmapped_jbl_name_uses_the_new_jbl_wordmark()
    {
        var profile = NokiaAccessoryCatalog.Resolve("JBL");

        Assert.Equal(AccessoryKind.Unknown, profile.Kind);
        Assert.Equal("jbl", profile.IconKey);
        Assert.Equal("JBL", profile.DisplayName);
    }

    [Fact]
    public void Mapped_jbl_playup_and_powerup_keep_their_product_icon_keys()
    {
        Assert.Equal("jbl-playup", NokiaAccessoryCatalog.Resolve("JBL PlayUp").IconKey);
        Assert.Equal("jbl-powerup", NokiaAccessoryCatalog.Resolve("JBL PowerUp").IconKey);
    }
}
