using SQLite;

namespace NokiaGadgets.Persistence;

[Table("treasure_tag_reminder_icons")]
public sealed class TreasureTagReminderRow
{
    [PrimaryKey]
    public string BluetoothAddress { get; set; } = string.Empty;

    public int Kind { get; set; }

    public byte[]? CustomImageBytes { get; set; }
}
