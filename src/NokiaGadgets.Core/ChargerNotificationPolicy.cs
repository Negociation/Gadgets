namespace NokiaGadgets.Core;

public static class ChargerNotificationPolicy
{
    public const string OwnAppToken = "NokiaGadgets.Uwp";

    public static bool ShouldBlink(
        bool ledEnabled,
        string? appId,
        IReadOnlyList<string>? excludedAppIds)
    {
        if (!ledEnabled || string.IsNullOrWhiteSpace(appId))
        {
            return false;
        }

        if (IsOwnApp(appId))
        {
            return false;
        }

        return !NotificationExclusionList.Contains(excludedAppIds, appId);
    }

    public static bool ShouldCountIgnored(
        bool ledEnabled,
        string? appId,
        IReadOnlyList<string>? excludedAppIds)
    {
        if (!ledEnabled || string.IsNullOrWhiteSpace(appId) || IsOwnApp(appId))
        {
            return false;
        }

        return NotificationExclusionList.Contains(excludedAppIds, appId);
    }

    public static bool IsOwnApp(string? appId)
    {
        return !string.IsNullOrWhiteSpace(appId)
            && appId!.IndexOf(OwnAppToken, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
