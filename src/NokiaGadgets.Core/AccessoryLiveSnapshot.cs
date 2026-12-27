using System.Text;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class AccessoryLiveSnapshot
{
    public AccessoryLiveSnapshot(string bluetoothAddress, bool isConnected, int? batteryPercent, bool? isCharging)
    {
        BluetoothAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        IsConnected = isConnected;
        BatteryPercent = isConnected && batteryPercent is >= 0 and <= 100 ? batteryPercent : null;
        IsCharging = isCharging;
    }

    public string BluetoothAddress { get; }
    public bool IsConnected { get; }
    public int? BatteryPercent { get; }
    public bool? IsCharging { get; }

    public static AccessoryLiveSnapshot FromDeviceHub(DeviceHubDeviceFile file, bool radioOn = true)
    {
        var connected = radioOn && file.IsConnected;
        return new AccessoryLiveSnapshot(
            file.BluetoothAddress,
            connected,
            connected ? file.BatteryPercent : null,
            connected && file.IsCharging);
    }

    internal ConnectedDevice ApplyTo(ConnectedDevice current)
    {
        if (!IsConnected)
        {
            return current.WithConnection(false);
        }

        return current.WithConnection(
            true,
            BatteryPercent ?? (current.IsConnected ? current.BatteryPercent : null),
            IsCharging ?? (current.IsConnected && current.IsCharging));
    }

    internal static bool Differs(ConnectedDevice first, ConnectedDevice second)
    {
        return first.IsConnected != second.IsConnected
            || first.BatteryPercent != second.BatteryPercent
            || first.IsCharging != second.IsCharging;
    }
}

// Detects listing changes persisted by any process, including background tasks.
public sealed class LiveListingTracker
{
    private string? _previous;

    public bool Observe(IReadOnlyList<DeviceTile> tiles)
    {
        var builder = new StringBuilder();
        foreach (var tile in tiles.OrderBy(item => item.BluetoothAddress, StringComparer.OrdinalIgnoreCase))
        {
            Append(builder, tile.BluetoothAddress);
            Append(builder, tile.DisplayName);
            Append(builder, tile.HardwareName);
            Append(builder, tile.IconKey);
            Append(builder, tile.IsConnected ? "1" : "0");
            Append(builder, tile.BatteryPercent?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty);
            Append(builder, tile.IsCharging ? "1" : "0");
        }

        var current = builder.ToString();
        var changed = _previous != null && !string.Equals(_previous, current, StringComparison.Ordinal);
        _previous = current;
        return changed;
    }

    private static void Append(StringBuilder builder, string? value)
    {
        value ??= string.Empty;
        builder.Append(value.Length).Append(':').Append(value);
    }
}
