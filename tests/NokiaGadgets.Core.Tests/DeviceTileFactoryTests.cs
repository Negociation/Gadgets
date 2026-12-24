using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceTileFactoryTests
{
    [Fact]
    public void Each_bluetooth_address_gets_its_own_tile_even_with_the_same_name()
    {
        var devices = new[]
        {
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:02", "Treasure Tag", isConnected: true),
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true)
        };

        var tiles = DeviceTileFactory.Create(devices);

        Assert.Equal(3, tiles.Count);
        Assert.Equal(3, tiles.Select(tile => tile.BluetoothAddress).Distinct().Count());
        Assert.All(tiles.Where(tile => tile.HardwareName == "Treasure Tag"), tile =>
        {
            Assert.Equal("Meu sensor Treasure Tag", tile.DisplayName);
            Assert.Equal("treasure-tag", tile.IconKey);
            Assert.Equal(AccessoryKind.TreasureTag, tile.Kind);
        });
        Assert.Contains(tiles, tile => tile.DisplayName == "Nokia BH-121" && tile.IconKey == "guru");
    }

    [Fact]
    public void Wireless_charger_tile_keeps_the_myrsky_icon_even_when_the_wizard_name_is_shown()
    {
        var tiles = DeviceTileFactory.Create(new[]
        {
            ConnectedDevice.Create("5C:31:3E:3B:95:9D", "Wireless Charger", isConnected: false)
        });

        var charger = Assert.Single(tiles);
        Assert.Equal("Carregador sem fio", charger.DisplayName);
        Assert.Equal("Nokia DT-903", charger.HardwareName);
        Assert.Equal("myrsky", charger.IconKey);
    }
}
