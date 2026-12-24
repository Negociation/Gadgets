using SQLite;

namespace NokiaGadgets.Persistence;

[Table("notification_exclusion_history")]
public sealed class NotificationExclusionHistoryRow
{
    [PrimaryKey]
    public string AppId { get; set; } = string.Empty;

    public DateTime? LastBlinkBlockedAtUtc { get; set; }

    public int IgnoredCount { get; set; }
}
