using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class TreasureTagReminderChoice
{
    private TreasureTagReminderIconKind _kindBeforeCustomPick = TreasureTagReminderIconKind.Default;
    private byte[]? _customImageBeforeCustomPick;

    public TreasureTagReminderIconKind Kind { get; private set; } = TreasureTagReminderIconKind.Default;

    public byte[]? CustomImageBytes { get; private set; }

    public void Load(TreasureTagReminderIconKind kind, byte[]? customImageBytes)
    {
        Kind = kind;
        CustomImageBytes = kind == TreasureTagReminderIconKind.Custom ? customImageBytes : null;
    }

    public void Select(TreasureTagReminderIconKind kind, byte[]? customImageBytes = null)
    {
        Kind = kind;
        if (kind == TreasureTagReminderIconKind.Custom)
        {
            if (customImageBytes != null && customImageBytes.Length > 0)
            {
                CustomImageBytes = customImageBytes;
            }

            return;
        }

        CustomImageBytes = null;
    }

    public void BeginCustomPick()
    {
        _kindBeforeCustomPick = Kind;
        _customImageBeforeCustomPick = CustomImageBytes;
        Kind = TreasureTagReminderIconKind.Custom;
    }

    public void CancelCustomPick()
    {
        Kind = _kindBeforeCustomPick;
        CustomImageBytes = _kindBeforeCustomPick == TreasureTagReminderIconKind.Custom
            ? _customImageBeforeCustomPick
            : null;
    }
}
