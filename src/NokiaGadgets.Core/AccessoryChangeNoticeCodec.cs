using System.Globalization;

namespace NokiaGadgets.Core;

public static class AccessoryChangeNoticeCodec
{
    public const string KindKey = "kind";
    public const string AddressKey = "address";
    public const string NameKey = "name";
    public const string ConnectedKey = "connected";
    public const string BatteryKey = "battery";
    public const int UnknownBattery = -1;

    public static IReadOnlyDictionary<string, object> Encode(AccessoryChangeNotice notice)
    {
        if (notice is null)
        {
            throw new ArgumentNullException(nameof(notice));
        }

        return new Dictionary<string, object>
        {
            [KindKey] = AccessoryMonitorSchedule.ChangeKind,
            [AddressKey] = notice.BluetoothAddress,
            [NameKey] = notice.Name,
            [ConnectedKey] = notice.IsConnected,
            [BatteryKey] = notice.BatteryPercent ?? UnknownBattery
        };
    }

    public static AccessoryChangeNotice? TryDecode(IReadOnlyDictionary<string, object>? values)
    {
        if (values is null
            || !TryReadString(values, KindKey, out var kind)
            || !string.Equals(kind, AccessoryMonitorSchedule.ChangeKind, StringComparison.Ordinal)
            || !TryReadString(values, AddressKey, out var address)
            || string.IsNullOrWhiteSpace(address))
        {
            return null;
        }

        TryReadString(values, NameKey, out var name);
        var connected = TryReadBool(values, ConnectedKey);
        int? battery = null;
        if (TryReadInt(values, BatteryKey, out var percent) && percent >= 0)
        {
            battery = percent;
        }

        return new AccessoryChangeNotice(address, name, connected, battery);
    }

    private static bool TryReadString(IReadOnlyDictionary<string, object> values, string key, out string value)
    {
        value = string.Empty;
        if (!values.TryGetValue(key, out var raw) || raw is null)
        {
            return false;
        }

        value = Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty;
        return true;
    }

    private static bool TryReadBool(IReadOnlyDictionary<string, object> values, string key)
    {
        if (!values.TryGetValue(key, out var raw) || raw is null)
        {
            return false;
        }

        if (raw is bool flag)
        {
            return flag;
        }

        return bool.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture), out var parsed) && parsed;
    }

    private static bool TryReadInt(IReadOnlyDictionary<string, object> values, string key, out int value)
    {
        value = 0;
        if (!values.TryGetValue(key, out var raw) || raw is null)
        {
            return false;
        }

        if (raw is int number)
        {
            value = number;
            return true;
        }

        return int.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}
