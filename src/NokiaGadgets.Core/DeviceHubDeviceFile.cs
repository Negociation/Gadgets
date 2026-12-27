using System.Globalization;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class DeviceHubDeviceFile
{
    public const string ConnectedState = "BDS_CONNECTED";
    public const string BatteryLevelKey = "batterylevel";
    public const string ChargingStatusKey = "chargingstatus";
    public const string AddressKey = "btaddress";
    public const string NameKey = "name";
    public const string StateKey = "state";

    private DeviceHubDeviceFile(
        string bluetoothAddress,
        string name,
        bool isConnected,
        int? batteryPercent,
        bool isCharging)
    {
        BluetoothAddress = bluetoothAddress;
        Name = name;
        IsConnected = isConnected;
        BatteryPercent = batteryPercent;
        IsCharging = isCharging;
    }

    public string BluetoothAddress { get; }

    public string Name { get; }

    public bool IsConnected { get; }

    public int? BatteryPercent { get; }

    public bool IsCharging { get; }

    public DeviceHubDeviceFile WithBattery(int batteryPercent)
    {
        return new DeviceHubDeviceFile(BluetoothAddress, Name, IsConnected, batteryPercent, IsCharging);
    }

    public static DeviceHubDeviceFile? TryParse(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        var fields = ParseFields(payload!);
        if (!fields.TryGetValue(AddressKey, out var address) || !ConnectedDevice.IsBluetoothAddress(address))
        {
            return null;
        }

        fields.TryGetValue(NameKey, out var name);
        fields.TryGetValue(StateKey, out var state);
        var battery = ReadPercent(fields, BatteryLevelKey);
        var charging = ReadFlag(fields, ChargingStatusKey);
        var connected = string.Equals(state, ConnectedState, StringComparison.OrdinalIgnoreCase);

        return new DeviceHubDeviceFile(
            ConnectedDevice.NormalizeAddress(address),
            name ?? string.Empty,
            connected,
            battery,
            charging);
    }

    private static Dictionary<string, string> ParseFields(string payload)
    {
        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var lines = payload.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries);
        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim('\r', ' ', '\t');
            var separator = line.IndexOf('|');
            if (separator <= 0 || separator == line.Length - 1)
            {
                continue;
            }

            var key = line.Substring(0, separator).Trim();
            var value = line.Substring(separator + 1).Trim();
            if (key.Length == 0 || fields.ContainsKey(key))
            {
                continue;
            }

            fields[key] = value;
        }

        return fields;
    }

    private static int? ReadPercent(IReadOnlyDictionary<string, string> fields, string key)
    {
        if (!fields.TryGetValue(key, out var text))
        {
            return null;
        }

        if (!int.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value))
        {
            return null;
        }

        return value is >= 0 and <= 100 ? value : null;
    }

    private static bool ReadFlag(IReadOnlyDictionary<string, string> fields, string key)
    {
        return fields.TryGetValue(key, out var text) && text == "1";
    }
}
