using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class LiveListingScanMerge
{
    public static IReadOnlyList<ConnectedDevice> PreserveNewerLiveConnections(
        IReadOnlyList<ConnectedDevice> scanned,
        IReadOnlyList<ConnectedDevice> stored,
        IReadOnlyDictionary<string, DateTime> updatedAtUtc,
        DateTime scanStartedUtc)
    {
        if (scanned is null)
        {
            throw new ArgumentNullException(nameof(scanned));
        }

        if (stored is null)
        {
            throw new ArgumentNullException(nameof(stored));
        }

        if (updatedAtUtc is null)
        {
            throw new ArgumentNullException(nameof(updatedAtUtc));
        }

        var storedByAddress = stored.ToDictionary(
            device => device.BluetoothAddress,
            StringComparer.OrdinalIgnoreCase);
        var merged = new List<ConnectedDevice>(scanned.Count);
        foreach (var scannedDevice in scanned)
        {
            if (storedByAddress.TryGetValue(scannedDevice.BluetoothAddress, out var storedDevice)
                && updatedAtUtc.TryGetValue(scannedDevice.BluetoothAddress, out var updatedAt)
                && updatedAt >= scanStartedUtc)
            {
                merged.Add(storedDevice.WithConnection(
                    storedDevice.IsConnected,
                    storedDevice.BatteryPercent,
                    storedDevice.IsCharging).WithAudio(scannedDevice.AudioLink, scannedDevice.HasMicrophone));
                continue;
            }

            merged.Add(scannedDevice);
        }

        return merged;
    }
}
