using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceGridFactory
{
    public static IReadOnlyList<DeviceGridItem> Create(IEnumerable<ConnectedDevice> devices)
    {
        var items = DeviceTileFactory.Create(devices)
            .Select(DeviceGridItem.FromDevice)
            .ToList();
        items.Add(DeviceGridItem.AddDevice);
        return items;
    }

    public static IReadOnlyList<DeviceGridItem> CreateFromTiles(IEnumerable<DeviceTile> tiles)
    {
        if (tiles is null)
        {
            throw new ArgumentNullException(nameof(tiles));
        }

        var devices = tiles.Select(tile => ConnectedDevice.Create(
            tile.BluetoothAddress,
            tile.HardwareName,
            tile.IsConnected,
            tile.BatteryPercent,
            tile.IsCharging));
        return Create(devices);
    }
}
