namespace NokiaGadgets.Core;

public static class ChargerBlinkReconcilePolicy
{
    public static bool ShouldRemainBlinking(
        bool ledEnabled,
        IReadOnlyList<string>? visibleAppIds,
        IReadOnlyList<string>? excludedAppIds,
        bool considerFocus = false,
        bool focusActive = false)
    {
        if (!ledEnabled || visibleAppIds == null || FocusAssistPolicy.ShouldSuppress(considerFocus, focusActive))
        {
            return false;
        }

        foreach (var appId in visibleAppIds)
        {
            if (ChargerNotificationPolicy.ShouldBlink(ledEnabled, appId, excludedAppIds))
            {
                return true;
            }
        }

        return false;
    }

    public static bool ShouldClear(
        bool ledEnabled,
        IReadOnlyList<string>? visibleAppIds,
        IReadOnlyList<string>? excludedAppIds)
    {
        return !ShouldRemainBlinking(ledEnabled, visibleAppIds, excludedAppIds);
    }
}
