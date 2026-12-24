namespace NokiaGadgets.Core;

internal static class BluetoothAddressSetStore
{
    public static void Add(string folder, string fileName, string bluetoothAddress)
    {
        var addresses = Read(folder, fileName).ToList();
        var normalized = NokiaGadgets.Domain.ConnectedDevice.NormalizeAddress(bluetoothAddress);
        if (!addresses.Contains(normalized, StringComparer.OrdinalIgnoreCase))
        {
            addresses.Add(normalized);
        }

        Write(folder, fileName, addresses);
    }

    public static void Remove(string folder, string fileName, string bluetoothAddress)
    {
        var normalized = NokiaGadgets.Domain.ConnectedDevice.NormalizeAddress(bluetoothAddress);
        Write(
            folder,
            fileName,
            Read(folder, fileName).Where(address => !string.Equals(address, normalized, StringComparison.OrdinalIgnoreCase)));
    }

    public static bool Contains(string folder, string fileName, string bluetoothAddress)
    {
        return BluetoothDisconnectHoldCodec.Contains(ReadText(folder, fileName), bluetoothAddress);
    }

    private static IReadOnlyList<string> Read(string folder, string fileName)
    {
        return BluetoothDisconnectHoldCodec.Decode(ReadText(folder, fileName));
    }

    private static string? ReadText(string folder, string fileName)
    {
        var path = Path.Combine(folder, fileName);
        return File.Exists(path) ? File.ReadAllText(path) : null;
    }

    private static void Write(string folder, string fileName, IEnumerable<string> addresses)
    {
        var path = Path.Combine(folder, fileName);
        var encoded = BluetoothDisconnectHoldCodec.Encode(addresses);
        if (string.IsNullOrEmpty(encoded))
        {
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            return;
        }

        File.WriteAllText(path, encoded);
    }
}
