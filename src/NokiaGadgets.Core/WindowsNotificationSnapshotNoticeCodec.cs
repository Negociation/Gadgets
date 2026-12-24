using System.Globalization;

namespace NokiaGadgets.Core;

public static class WindowsNotificationSnapshotNoticeCodec
{
    public const string KindKey = "kind";
    public const string AppIdsKey = "appIds";

    public static IReadOnlyDictionary<string, object> Encode(WindowsNotificationSnapshotNotice notice)
    {
        if (notice is null)
        {
            throw new ArgumentNullException(nameof(notice));
        }

        return new Dictionary<string, object>
        {
            [KindKey] = AccessoryMonitorSchedule.WindowsNotificationSnapshotKind,
            [AppIdsKey] = string.Join("\n", notice.VisibleAppIds)
        };
    }

    public static WindowsNotificationSnapshotNotice? TryDecode(IReadOnlyDictionary<string, object>? values)
    {
        if (values is null
            || !TryReadString(values, KindKey, out var kind)
            || !string.Equals(kind, AccessoryMonitorSchedule.WindowsNotificationSnapshotKind, StringComparison.Ordinal))
        {
            return null;
        }

        TryReadString(values, AppIdsKey, out var rawIds);
        var appIds = rawIds
            .Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
            .ToList();
        return new WindowsNotificationSnapshotNotice(appIds);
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
