using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class BluetoothMockDeviceCatalogTests
{
    [Fact]
    public void Empty_catalog_text_yields_no_mock_devices()
    {
        Assert.Empty(BluetoothMockDeviceCatalog.Parse(null));
        Assert.Empty(BluetoothMockDeviceCatalog.Parse(""));
        Assert.Empty(BluetoothMockDeviceCatalog.Parse("   \n# comment"));
    }

    [Fact]
    public void Catalog_text_creates_the_treasure_tag_mock_used_on_the_listing()
    {
        var devices = BluetoothMockDeviceCatalog.Parse(
            "AA:AA:AA:AA:AA:01|Treasure Tag|1|81");

        var tag = Assert.Single(devices);
        Assert.Equal("AA:AA:AA:AA:AA:01", tag.BluetoothAddress);
        Assert.Equal("Treasure Tag", tag.Name);
        Assert.True(tag.IsConnected);
        Assert.Equal(81, tag.BatteryPercent);
        Assert.True(BluetoothMockDeviceCatalog.Contains(devices, "aaaaaaaaaa01"));
        Assert.False(BluetoothMockDeviceCatalog.Contains(devices, "60:F4:3A:B4:9A:6F"));
    }

    [Fact]
    public void Catalog_file_name_is_the_local_state_mock_list()
    {
        Assert.Equal("mock-bluetooth-devices.txt", BluetoothMockDeviceCatalog.FileName);
    }

    [Fact]
    public void Listing_scan_adds_mock_surface_devices_without_replacing_a_real_address()
    {
        var scanned = new[]
        {
            ConnectedDevice.Create("F5:11:82:D1:F4:A7", "Surface Slim Pen 2", isConnected: true, batteryPercent: 71)
        };
        var mocks = BluetoothMockDeviceCatalog.Parse(
            "5F:11:82:D1:F4:05|Surface Arc Mouse|1|88\nF5:11:82:D1:F4:A7|Surface Slim Pen 2|1|12");

        var merged = BluetoothMockDeviceCatalog.Merge(scanned, mocks);

        Assert.Equal(2, merged.Count);
        Assert.Contains(merged, device => device.Name == "Surface Arc Mouse" && device.BatteryPercent == 88 && device.IsConnected);
        var realPen = Assert.Single(merged, device => device.BluetoothAddress == "F5:11:82:D1:F4:A7");
        Assert.Equal("Surface Slim Pen 2", realPen.Name);
        Assert.Equal(71, realPen.BatteryPercent);
    }
}
