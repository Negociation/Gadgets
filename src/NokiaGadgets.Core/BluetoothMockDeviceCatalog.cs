using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class BluetoothMockDeviceCatalog
{
    public const string FileName = "mock-bluetooth-devices.txt";

    public static IReadOnlyList<ConnectedDevice> Parse(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<ConnectedDevice>();
        }

        var devices = new List<ConnectedDevice>();
        foreach (var rawLine in text!.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var line = rawLine.Trim();
            if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
            {
                continue;
            }

            var parts = line.Split('|');
            if (parts.Length < 2)
            {
                continue;
            }

            var address = ConnectedDevice.NormalizeAddress(parts[0]);
            var name = parts[1].Trim();
            if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(name))
            {
                continue;
            }

            var isConnected = parts.Length < 3 || !string.Equals(parts[2].Trim(), "0", StringComparison.Ordinal);
            int? batteryPercent = null;
            if (parts.Length >= 4 && int.TryParse(parts[3].Trim(), out var parsedBattery))
            {
                batteryPercent = parsedBattery;
            }

            devices.Add(ConnectedDevice.Create(address, name, isConnected, batteryPercent));
        }

        return devices;
    }

    public static bool Contains(IReadOnlyList<ConnectedDevice> devices, string? bluetoothAddress)
    {
        if (devices is null || string.IsNullOrWhiteSpace(bluetoothAddress))
        {
            return false;
        }

        var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress!);
        return devices.Any(device =>
            string.Equals(device.BluetoothAddress, normalized, StringComparison.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<ConnectedDevice> Merge(
        IEnumerable<ConnectedDevice> scanned,
        IReadOnlyList<ConnectedDevice> mocks)
    {
        var devices = new List<ConnectedDevice>();
        var addresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (scanned is not null)
        {
            foreach (var device in scanned)
            {
                if (device is null || !addresses.Add(device.BluetoothAddress))
                {
                    continue;
                }

                devices.Add(device);
            }
        }

        if (mocks is null)
        {
            return devices;
        }

        foreach (var mock in mocks)
        {
            if (mock is null || !addresses.Add(mock.BluetoothAddress))
            {
                continue;
            }

            devices.Add(mock);
        }

        return devices;
    }
}
