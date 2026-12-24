using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceTileFactory
{
    public static IReadOnlyList<DeviceTile> Create(IEnumerable<ConnectedDevice> devices)
    {
        return devices
            .GroupBy(device => device.BluetoothAddress, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .Select(CreateTile)
            .OrderBy(tile => tile.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(tile => tile.BluetoothAddress, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static DeviceTile CreateTile(ConnectedDevice device)
    {
        var profile = NokiaAccessoryCatalog.Resolve(device);
        var names = DeviceTileNaming.Resolve(device, customName: null);
        return new DeviceTile(
            device.BluetoothAddress,
            names.DisplayName,
            names.HardwareName,
            profile.IconKey,
            profile.Kind,
            profile.Transport,
            device.IsConnected,
            device.BatteryPercent,
            device.IsCharging);
    }
}
