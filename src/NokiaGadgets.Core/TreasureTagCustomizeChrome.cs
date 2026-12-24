using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagCustomizeChrome
{
    public const string AccentHex = TreasureTagWizardViewModel.OrangeAccentHex;

    public const string PlaySoundBackgroundHex = AccentHex;

    public static bool IsTreasureTagFamily(AccessoryKind kind)
    {
        return kind is AccessoryKind.TreasureTag or AccessoryKind.TreasureTagMini or AccessoryKind.Valora;
    }

    public static bool ShowsIconGrid(AccessoryKind kind)
    {
        return IsTreasureTagFamily(kind);
    }

    public static bool ShowsButtonHint(AccessoryKind kind)
    {
        return kind is AccessoryKind.TreasureTag or AccessoryKind.Valora;
    }

    public static bool ShowsPlaySound(AccessoryKind kind)
    {
        return kind is AccessoryKind.TreasureTag or AccessoryKind.Valora;
    }
}
