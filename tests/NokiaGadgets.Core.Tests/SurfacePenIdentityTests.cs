using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class SurfacePenIdentityTests
{
    [Fact]
    public void Connected_pen_shows_serial_firmware_and_software_when_gatt_returns_text()
    {
        var identity = SurfacePenIdentity.FromReads(
            AccessoryKind.SurfaceSlimPen2,
            isConnected: true,
            serial: "0F3DG3B261300D",
            firmware: "5.150.139",
            software: "5.150.139");

        Assert.True(identity.ShowsSerial);
        Assert.True(identity.ShowsFirmware);
        Assert.True(identity.ShowsSoftware);
        Assert.Equal("0F3DG3B261300D", identity.SerialNumber);
        Assert.Equal("5.150.139", identity.FirmwareVersion);
        Assert.Equal("5.150.139", identity.SoftwareVersion);
    }

    [Fact]
    public void Known_serial_stays_visible_when_the_pen_is_disconnected()
    {
        var disconnected = SurfacePenIdentity.FromReads(
            AccessoryKind.SurfaceSlimPen2,
            isConnected: false,
            serial: "0F3DG3B261300D",
            firmware: "5.150.139",
            software: "5.150.139");

        Assert.True(disconnected.ShowsSerial);
        Assert.Equal("0F3DG3B261300D", disconnected.SerialNumber);
        Assert.Equal("5.150.139", disconnected.FirmwareVersion);
        Assert.Equal("5.150.139", disconnected.SoftwareVersion);
    }

    [Fact]
    public void Cached_identity_fills_gaps_when_gatt_returns_nothing()
    {
        var identity = SurfacePenIdentity.FromReads(
            AccessoryKind.SurfaceSlimPen2,
            isConnected: false,
            serial: null,
            firmware: " ",
            software: null,
            cachedSerial: "0F3DG3B261300D",
            cachedFirmware: "5.150.139",
            cachedSoftware: "5.150.139");

        Assert.Equal("0F3DG3B261300D", identity.SerialNumber);
        Assert.Equal("5.150.139", identity.FirmwareVersion);
        Assert.Equal("5.150.139", identity.SoftwareVersion);
    }

    [Fact]
    public void Missing_reads_hide_the_identity_fields()
    {
        var empty = SurfacePenIdentity.FromReads(
            AccessoryKind.SurfaceSlimPen,
            isConnected: true,
            serial: " ",
            firmware: null,
            software: "");

        Assert.False(empty.ShowsSerial);
        Assert.False(empty.ShowsFirmware);
        Assert.False(empty.ShowsSoftware);
    }

    [Fact]
    public void Non_pen_devices_do_not_use_the_pen_identity_reader()
    {
        Assert.False(SurfaceAccessoryCatalog.ReadsDeviceInformation(AccessoryKind.Bh121));
        Assert.True(SurfaceAccessoryCatalog.ReadsDeviceInformation(AccessoryKind.SurfaceSlimPen2));
        Assert.True(SurfaceAccessoryCatalog.IsPen(AccessoryKind.SurfacePen));
        Assert.True(SurfaceAccessoryCatalog.IsPen(AccessoryKind.SurfaceSlimPen));
    }

    [Fact]
    public void Surface_arc_mouse_shows_gatt_identity_when_device_information_returns_text()
    {
        var identity = SurfacePenIdentity.FromReads(
            AccessoryKind.SurfaceArcMouse,
            isConnected: true,
            serial: "ARC-MOUSE-F405",
            firmware: "4.12.8",
            software: "4.12.8");

        Assert.True(SurfaceAccessoryCatalog.ReadsDeviceInformation(AccessoryKind.SurfaceArcMouse));
        Assert.True(identity.ShowsSerial);
        Assert.Equal("ARC-MOUSE-F405", identity.SerialNumber);
        Assert.Equal("4.12.8", identity.FirmwareVersion);
        Assert.Equal("4.12.8", identity.SoftwareVersion);
    }
}
