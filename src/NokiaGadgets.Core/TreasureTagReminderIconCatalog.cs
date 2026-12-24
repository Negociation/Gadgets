using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagReminderIconCatalog
{
    public static IReadOnlyList<TreasureTagReminderIconKind> PickerKinds { get; } = new[]
    {
        TreasureTagReminderIconKind.Default,
        TreasureTagReminderIconKind.Keys,
        TreasureTagReminderIconKind.Wallet,
        TreasureTagReminderIconKind.Bag,
        TreasureTagReminderIconKind.Backpack,
        TreasureTagReminderIconKind.Suitcase,
        TreasureTagReminderIconKind.Umbrella,
        TreasureTagReminderIconKind.Star,
        TreasureTagReminderIconKind.Heart,
        TreasureTagReminderIconKind.Toy,
        TreasureTagReminderIconKind.Car,
        TreasureTagReminderIconKind.Bicycle,
        TreasureTagReminderIconKind.Custom
    };

    public static string PickerAssetName(TreasureTagReminderIconKind kind)
    {
        return "Ic_UseFindConfigure_TreasureTag_" + AssetSuffix(kind);
    }

    public static string ListAssetName(TreasureTagReminderIconKind kind)
    {
        return kind == TreasureTagReminderIconKind.Default
            ? "Ic_TreasureTag_Default"
            : "Ic_TreasureTag_" + AssetSuffix(kind);
    }

    public static bool AllowsUpload(TreasureTagReminderIconKind kind)
    {
        return kind == TreasureTagReminderIconKind.Custom;
    }

    private static string AssetSuffix(TreasureTagReminderIconKind kind)
    {
        return kind switch
        {
            TreasureTagReminderIconKind.Keys => "Keys",
            TreasureTagReminderIconKind.Wallet => "Wallet",
            TreasureTagReminderIconKind.Bag => "Bag",
            TreasureTagReminderIconKind.Backpack => "Backpack",
            TreasureTagReminderIconKind.Suitcase => "Suitcase",
            TreasureTagReminderIconKind.Umbrella => "Umbrella",
            TreasureTagReminderIconKind.Star => "Star",
            TreasureTagReminderIconKind.Heart => "Heart",
            TreasureTagReminderIconKind.Toy => "Toy",
            TreasureTagReminderIconKind.Car => "Car",
            TreasureTagReminderIconKind.Bicycle => "Bicycle",
            TreasureTagReminderIconKind.Custom => "Default",
            _ => "Default"
        };
    }
}
