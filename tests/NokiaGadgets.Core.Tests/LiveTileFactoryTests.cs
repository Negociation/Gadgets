using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class LiveTileFactoryTests
{
    [Fact]
    public void Primary_tile_lists_how_many_devices_are_connected()
    {
        var devices = new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 100),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: false)
        };

        var tile = LiveTileFactory.ForApplication(devices);

        Assert.Equal("1 dispositivo conectado", tile.Summary);
        Assert.Contains("TileMedium", tile.MediumXml);
        Assert.Contains("1 dispositivo conectado", tile.MediumXml);
        Assert.Contains("TileWide", tile.WideXml);
        Assert.Contains("TileLarge", tile.LargeXml);
    }

    [Fact]
    public void Connected_gadget_tile_uses_transparent_background_and_device_icon()
    {
        var device = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 100);

        var tile = LiveTileFactory.ForDevice(device);

        Assert.Equal("gadget-F065DD8FEEF5", tile.TileId);
        Assert.Equal("transparent", tile.BackgroundColor);
        Assert.Equal("ms-appx:///Assets/Devices/guru.png", tile.IconUri);
        Assert.True(tile.SmallRotates);
        Assert.Contains("Nokia BH-121", tile.SmallQueueXml[1]);
        Assert.Contains("100%", tile.SmallQueueXml[1]);
        Assert.Contains("Nokia BH-121", tile.MediumXml);
        Assert.Contains("100%", tile.MediumXml);
        Assert.DoesNotContain("hint-crop", tile.MediumXml);
        Assert.Contains("Assets/Devices/guru.png", tile.LargeXml);
        Assert.Contains("Nokia BH-121", tile.LargeXml);
        Assert.Contains("100%", tile.LargeXml);
    }

    [Fact]
    public void Disconnected_gadget_tile_uses_black_background()
    {
        var device = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: false, batteryPercent: 100);

        var tile = LiveTileFactory.ForDevice(device);

        Assert.Equal("black", tile.BackgroundColor);
        Assert.Contains("Desconectado", tile.MediumXml);
    }

    [Fact]
    public void Start_tile_uses_wizard_name_and_keeps_hardware_name_as_subtle_caption()
    {
        var device = ConnectedDevice.Create("5C:31:3E:3B:95:9D", "Wireless Charger", isConnected: false);

        var tile = LiveTileFactory.ForDevice(device, "Carregador sem fio");

        Assert.Equal("Carregador sem fio", tile.DisplayName);
        Assert.Contains("Carregador sem fio", tile.MediumXml);
        Assert.Contains("captionSubtle", tile.MediumXml);
        Assert.Contains("Nokia DT-903 • Desconectado", tile.MediumXml);
        Assert.DoesNotContain("Wireless Charger", tile.DisplayName);
        Assert.Equal("ms-appx:///Assets/Devices/myrsky.png", tile.IconUri);
        Assert.Contains("Assets/Devices/myrsky.png", tile.LargeXml);
        Assert.DoesNotContain("generic-bluetooth", tile.IconUri);
    }

    [Fact]
    public void Surface_slim_pen_2_live_tile_uses_the_generic_bluetooth_art()
    {
        var device = ConnectedDevice.Create("F5:11:82:D1:F4:A7", "Surface Slim Pen 2", isConnected: false);

        var tile = LiveTileFactory.ForDevice(device);

        Assert.Equal("ms-appx:///Assets/Devices/generic-bluetooth.png", tile.IconUri);
        Assert.Contains("Assets/Devices/generic-bluetooth.png", tile.LargeXml);
        Assert.DoesNotContain("Assets/Devices/slim-pen-2.png", tile.IconUri);
    }
}
