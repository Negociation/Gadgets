namespace NokiaGadgets.Core;

public static class TreasureTagNotificationPolicy
{
    public static bool ShouldAlert(
        bool alertEnabled,
        string? appId,
        IReadOnlyList<string>? includedAppIds)
    {
        if (!alertEnabled || string.IsNullOrWhiteSpace(appId) || ChargerNotificationPolicy.IsOwnApp(appId))
        {
            return false;
        }

        return NotificationExclusionList.Contains(includedAppIds, appId);
    }
}
