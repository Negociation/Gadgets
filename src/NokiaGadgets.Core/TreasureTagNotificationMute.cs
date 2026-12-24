namespace NokiaGadgets.Core;

public static class TreasureTagNotificationMute
{
    public static bool ShouldSilence(
        bool quietZoneEnabled,
        string? currentSsid,
        IReadOnlyList<string>? markedSsids,
        bool quietTimeEnabled,
        DateTime now,
        TimeSpan quietTimeStart,
        TimeSpan quietTimeEnd,
        bool considerFocus,
        bool focusActive)
    {
        return QuietZonePolicy.ShouldSilence(quietZoneEnabled, currentSsid, markedSsids)
            || QuietTimePolicy.ShouldSilence(quietTimeEnabled, now, quietTimeStart, quietTimeEnd)
            || FocusAssistPolicy.ShouldSuppress(considerFocus, focusActive);
    }
}
