using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagIconPickerVisual
{
    public const double SelectedOpacity = 1;

    public const double UnselectedOpacity = 0.4;

    public static double Opacity(bool isSelected)
    {
        return isSelected ? SelectedOpacity : UnselectedOpacity;
    }

    public static string AssetName(TreasureTagReminderIconKind kind)
    {
        return TreasureTagReminderIconCatalog.ListAssetName(kind);
    }
}
