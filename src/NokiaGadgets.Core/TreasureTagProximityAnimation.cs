using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagProximityAnimation
{
    public static bool ShowsTagMusicNote(AccessoryKind kind)
    {
        return kind != AccessoryKind.TreasureTagMini;
    }

    public static string TagImageKey(AccessoryKind kind)
    {
        if (kind == AccessoryKind.TreasureTagMini)
        {
            return "Tutorial_TreasureTagMini_Medium";
        }

        if (kind == AccessoryKind.Valora)
        {
            return "Tutorial_Valora_Medium";
        }

        return "Tutorial_TreasureTag_Medium";
    }
}
