using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class BluetoothMockGattCatalogTests
{
    [Fact]
    public void Mock_surface_arc_mouse_returns_the_listing_battery_percent()
    {
        var mocks = BluetoothMockDeviceCatalog.Parse("5F:11:82:D1:F4:05|Surface Arc Mouse|1|88");

        var battery = BluetoothMockGattCatalog.ReadByte(
            mocks,
            "5f1182d1f405",
            NokiaUuids.Battery,
            NokiaUuids.BatteryLevel);

        Assert.Equal((byte)88, battery);
    }

    [Fact]
    public void Mock_surface_arc_mouse_returns_device_information_strings()
    {
        var mocks = BluetoothMockDeviceCatalog.Parse("5F:11:82:D1:F4:05|Surface Arc Mouse|1|88");

        var serial = BluetoothMockGattCatalog.ReadString(mocks, "5F:11:82:D1:F4:05", NokiaUuids.SerialNumber);
        var firmware = BluetoothMockGattCatalog.ReadString(mocks, "5F:11:82:D1:F4:05", NokiaUuids.FirmwareRevision);
        var software = BluetoothMockGattCatalog.ReadString(mocks, "5F:11:82:D1:F4:05", NokiaUuids.SoftwareRevision);

        Assert.Equal("ARC-MOUSE-F405", serial);
        Assert.Equal("4.12.8", firmware);
        Assert.Equal("4.12.8", software);
    }

    [Fact]
    public void Classic_surface_pen_mock_has_no_device_information_strings()
    {
        var mocks = BluetoothMockDeviceCatalog.Parse("5F:11:82:D1:F4:03|Surface Pen|1|58");

        Assert.Null(BluetoothMockGattCatalog.ReadString(mocks, "5F:11:82:D1:F4:03", NokiaUuids.SerialNumber));
        Assert.Null(BluetoothMockGattCatalog.ReadByte(
            mocks,
            "5F:11:82:D1:F4:03",
            NokiaUuids.Battery,
            NokiaUuids.BatteryLevel));
    }

    [Fact]
    public void Unknown_address_is_not_treated_as_a_mock_gatt_device()
    {
        var mocks = BluetoothMockDeviceCatalog.Parse("5F:11:82:D1:F4:05|Surface Arc Mouse|1|88");

        Assert.Null(BluetoothMockGattCatalog.ReadByte(
            mocks,
            "F5:11:82:D1:F4:A7",
            NokiaUuids.Battery,
            NokiaUuids.BatteryLevel));
        Assert.Null(BluetoothMockGattCatalog.ReadString(mocks, "F5:11:82:D1:F4:A7", NokiaUuids.SerialNumber));
    }
}
