using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceHubBatteryMerge
{
    public static IReadOnlyList<ConnectedDevice> Apply(
        IReadOnlyList<ConnectedDevice> scanned,
        IReadOnlyList<DeviceHubDeviceFile> files,
        bool useModernClient)
    {
        if (scanned is null)
        {
            throw new ArgumentNullException(nameof(scanned));
        }

        if (!useModernClient || files is null || files.Count == 0)
        {
            return scanned;
        }

        var byAddress = new Dictionary<string, DeviceHubDeviceFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
        {
            if (file?.BluetoothAddress is null)
            {
                continue;
            }

            byAddress[file.BluetoothAddress] = file;
        }

        var merged = new List<ConnectedDevice>(scanned.Count + byAddress.Count);
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var device in scanned)
        {
            seen.Add(device.BluetoothAddress);
            merged.Add(ApplyOne(device, byAddress));
        }

        foreach (var file in byAddress.Values)
        {
            if (seen.Contains(file.BluetoothAddress))
            {
                continue;
            }

            merged.Add(ConnectedDevice.Create(
                file.BluetoothAddress,
                file.Name,
                file.IsConnected,
                file.BatteryPercent,
                file.IsCharging));
        }

        return merged;
    }

    public static IReadOnlyList<ConnectedDevice> ApplyAuthoritative(
        IReadOnlyList<ConnectedDevice> scanned,
        IReadOnlyList<DeviceHubDeviceFile> files)
    {
        if (scanned is null)
        {
            throw new ArgumentNullException(nameof(scanned));
        }

        if (files is null || files.Count == 0)
        {
            return scanned;
        }

        var byAddress = new Dictionary<string, DeviceHubDeviceFile>(StringComparer.OrdinalIgnoreCase);
        foreach (var file in files)
        {
            if (file?.BluetoothAddress != null)
            {
                byAddress[file.BluetoothAddress] = file;
            }
        }

        var merged = new List<ConnectedDevice>(scanned.Count + byAddress.Count);
        foreach (var device in scanned)
        {
            if (!byAddress.TryGetValue(device.BluetoothAddress, out var file))
            {
                merged.Add(device);
                continue;
            }

            byAddress.Remove(device.BluetoothAddress);
            if (!file.IsConnected)
            {
                merged.Add(device.WithConnection(false, null, false));
                continue;
            }

            var battery = file.BatteryPercent ?? (device.IsConnected ? device.BatteryPercent : null);
            merged.Add(device.WithConnection(true, battery, file.IsCharging));
        }

        foreach (var file in byAddress.Values)
        {
            merged.Add(ConnectedDevice.Create(
                file.BluetoothAddress,
                file.Name,
                file.IsConnected,
                file.IsConnected ? file.BatteryPercent : null,
                file.IsCharging));
        }

        return merged;
    }

    private static ConnectedDevice ApplyOne(
        ConnectedDevice device,
        IReadOnlyDictionary<string, DeviceHubDeviceFile> files)
    {
        if (!files.TryGetValue(device.BluetoothAddress, out var file))
        {
            return device;
        }

        if (file.BatteryPercent is null)
        {
            if (!device.IsConnected && file.IsConnected)
            {
                return device.WithConnection(true, device.BatteryPercent, file.IsCharging);
            }

            return device;
        }

        if (!device.IsConnected && !file.IsConnected)
        {
            return device;
        }

        return device.WithConnection(true, file.BatteryPercent, file.IsCharging);
    }
}
