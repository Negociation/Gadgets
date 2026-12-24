namespace NokiaGadgets.Core;

public static class ExclusionBlockStamp
{
    public static DateTime? VisibleSince(bool isBlocked, DateTime? lastBlinkBlockedAtUtc)
    {
        if (!isBlocked || lastBlinkBlockedAtUtc == null)
        {
            return null;
        }

        return lastBlinkBlockedAtUtc;
    }
}
