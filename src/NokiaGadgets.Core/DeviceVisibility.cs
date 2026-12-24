using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceVisibility
{
    public static IReadOnlyList<ConnectedDevice> ExcludeRemoved(
        IEnumerable<ConnectedDevice> devices,
        IEnumerable<string> removedAddresses)
    {
        var hidden = new HashSet<string>(
            removedAddresses.Select(ConnectedDevice.NormalizeAddress),
            StringComparer.OrdinalIgnoreCase);

        return devices
            .Where(device => !hidden.Contains(device.BluetoothAddress))
            .ToList();
    }
}
