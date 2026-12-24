using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceGridFactoryTests
{
    [Fact]
    public void Grid_always_ends_with_the_add_device_tile()
    {
        var items = DeviceGridFactory.Create(Array.Empty<ConnectedDevice>());

        Assert.Single(items);
        Assert.True(items[0].IsAddDevice);
        Assert.Equal("Adicionar Dispositivo", items[0].DisplayName);
        Assert.Equal("add-device", items[0].IconKey);
    }

    [Fact]
    public void Grid_keeps_one_tile_per_device_and_appends_add_device()
    {
        var devices = new[]
        {
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:02", "Treasure Tag", isConnected: true),
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true)
        };

        var items = DeviceGridFactory.Create(devices);

        Assert.Equal(4, items.Count);
        Assert.Equal(3, items.Count(item => !item.IsAddDevice));
        Assert.True(items[^1].IsAddDevice);
        Assert.Equal("Adicionar Dispositivo", items[^1].DisplayName);
        Assert.Equal("add-device", items[^1].IconKey);
        Assert.All(items.Take(3), item => Assert.False(item.IsAddDevice));
    }

    [Fact]
    public void Rebuilding_the_listing_from_tiles_keeps_the_dt903_myrsky_icon()
    {
        var tiles = DeviceTileFactory.Create(new[]
        {
            ConnectedDevice.Create("5C:31:3E:3B:95:9D", "Wireless Charger", isConnected: false)
        });

        var items = DeviceGridFactory.CreateFromTiles(tiles);
        var charger = Assert.Single(items, item => !item.IsAddDevice);

        Assert.Equal("Carregador sem fio", charger.DisplayName);
        Assert.Equal("Nokia DT-903", charger.HardwareName);
        Assert.Equal("myrsky", charger.IconKey);
    }
}
