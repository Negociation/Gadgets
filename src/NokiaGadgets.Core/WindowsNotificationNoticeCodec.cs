using System.Globalization;

namespace NokiaGadgets.Core;

public static class WindowsNotificationNoticeCodec
{
    public const string KindKey = "kind";
    public const string AppIdKey = "appId";
    public const string AppNameKey = "appName";
    public const string NotificationIdKey = "notificationId";
    public const string EndedKey = "ended";

    public static IReadOnlyDictionary<string, object> Encode(WindowsNotificationNotice notice)
    {
        if (notice is null)
        {
            throw new ArgumentNullException(nameof(notice));
        }

        return new Dictionary<string, object>
        {
            [KindKey] = AccessoryMonitorSchedule.WindowsNotificationKind,
            [AppIdKey] = notice.AppId,
            [AppNameKey] = notice.AppName,
            [NotificationIdKey] = notice.NotificationId,
            [EndedKey] = notice.IsEnded ? "1" : "0"
        };
    }

    public static WindowsNotificationNotice? TryDecode(IReadOnlyDictionary<string, object>? values)
    {
        if (values is null
            || !TryReadString(values, KindKey, out var kind)
            || !string.Equals(kind, AccessoryMonitorSchedule.WindowsNotificationKind, StringComparison.Ordinal)
            || !TryReadString(values, AppIdKey, out var appId))
        {
            return null;
        }

        TryReadString(values, AppNameKey, out var appName);
        uint notificationId = 0;
        if (values.TryGetValue(NotificationIdKey, out var rawId) && rawId != null)
        {
            uint.TryParse(Convert.ToString(rawId, CultureInfo.InvariantCulture), NumberStyles.Integer, CultureInfo.InvariantCulture, out notificationId);
        }

        TryReadString(values, EndedKey, out var endedRaw);
        var ended = string.Equals(endedRaw, "1", StringComparison.Ordinal)
            || string.Equals(endedRaw, "true", StringComparison.OrdinalIgnoreCase);

        if (string.IsNullOrWhiteSpace(appId) && notificationId == 0)
        {
            return null;
        }

        return new WindowsNotificationNotice(appId, appName, notificationId, ended);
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
}
