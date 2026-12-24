using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class BluetoothDisconnectHoldCodec
{
    public static string Encode(IEnumerable<string> addresses)
    {
        return string.Join(
            "\n",
            (addresses ?? Array.Empty<string>())
                .Select(ConnectedDevice.NormalizeAddress)
                .Where(ConnectedDevice.IsBluetoothAddress)
                .Distinct(StringComparer.OrdinalIgnoreCase));
    }

    public static IReadOnlyList<string> Decode(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return Array.Empty<string>();
        }

        return payload!
            .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .Select(ConnectedDevice.NormalizeAddress)
            .Where(ConnectedDevice.IsBluetoothAddress)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static bool Contains(string? payload, string bluetoothAddress)
    {
        var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        return Decode(payload).Any(address =>
            string.Equals(address, normalized, StringComparison.OrdinalIgnoreCase));
    }
}
