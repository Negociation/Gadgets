using System.Globalization;

namespace NokiaGadgets.Core;

public static class TreasureTagAlertNoticeCodec
{
    public const string KindKey = "kind";
    public const string AddressKey = "address";
    public const string NameKey = "name";
    public const string AlertKey = "alert";
    public const string ValueKey = "value";
    public const string KeyPressAlert = "key-press";
    public const string MotionAlert = "motion";

    public static IReadOnlyDictionary<string, object> Encode(TreasureTagAlertNotice notice)
    {
        if (notice is null)
        {
            throw new ArgumentNullException(nameof(notice));
        }

        return new Dictionary<string, object>
        {
            [KindKey] = AccessoryMonitorSchedule.TreasureTagAlertKind,
            [AddressKey] = notice.BluetoothAddress,
            [NameKey] = notice.Name,
            [AlertKey] = notice.Kind == TreasureTagAlertKind.Motion ? MotionAlert : KeyPressAlert,
            [ValueKey] = notice.Value
        };
    }

    public static TreasureTagAlertNotice? TryDecode(IReadOnlyDictionary<string, object>? values)
    {
        if (values is null
            || !TryReadString(values, KindKey, out var kind)
            || !string.Equals(kind, AccessoryMonitorSchedule.TreasureTagAlertKind, StringComparison.Ordinal)
            || !TryReadString(values, AddressKey, out var address)
            || string.IsNullOrWhiteSpace(address)
            || !TryReadString(values, AlertKey, out var alert))
        {
            return null;
        }

        TryReadString(values, NameKey, out var name);
        TryReadByte(values, ValueKey, out var value);
        var alertKind = string.Equals(alert, MotionAlert, StringComparison.Ordinal)
            ? TreasureTagAlertKind.Motion
            : TreasureTagAlertKind.KeyPress;
        return new TreasureTagAlertNotice(address, name, alertKind, value);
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

    private static bool TryReadByte(IReadOnlyDictionary<string, object> values, string key, out byte value)
    {
        value = 0;
        if (!values.TryGetValue(key, out var raw) || raw is null)
        {
            return false;
        }

        if (raw is byte typed)
        {
            value = typed;
            return true;
        }

        if (raw is int number && number is >= 0 and <= 255)
        {
            value = (byte)number;
            return true;
        }

        return byte.TryParse(Convert.ToString(raw, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out value);
    }
}
