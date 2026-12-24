namespace NokiaGadgets.Domain;

public sealed class NotificationExclusionHistory
{
    public NotificationExclusionHistory(string appId, DateTime? lastBlinkBlockedAtUtc, int ignoredCount)
    {
        AppId = appId ?? string.Empty;
        LastBlinkBlockedAtUtc = lastBlinkBlockedAtUtc;
        IgnoredCount = ignoredCount < 0 ? 0 : ignoredCount;
    }

    public string AppId { get; }

    public DateTime? LastBlinkBlockedAtUtc { get; }

    public int IgnoredCount { get; }
}
