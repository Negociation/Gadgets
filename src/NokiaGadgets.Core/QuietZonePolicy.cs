namespace NokiaGadgets.Core;

public static class QuietZonePolicy
{
    public static bool ShouldSilence(
        bool quietZoneEnabled,
        string? currentSsid,
        IReadOnlyList<string>? markedSsids)
    {
        if (!quietZoneEnabled || string.IsNullOrWhiteSpace(currentSsid))
        {
            return false;
        }

        return QuietZoneNetworkList.Contains(markedSsids, currentSsid);
    }
}
