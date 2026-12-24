using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagFindChrome
{
    public const string PlaySoundBackgroundHex = TreasureTagCustomizeChrome.PlaySoundBackgroundHex;

    public static bool ShowsPlaySound(AccessoryKind kind)
    {
        return TreasureTagCustomizeChrome.ShowsPlaySound(kind);
    }

    public static bool ShowsMap(AccessoryKind kind)
    {
        return kind != AccessoryKind.Unknown;
    }

    public static bool PlaySoundIsToggle(AccessoryKind kind)
    {
        return ShowsPlaySound(kind);
    }

    public static bool ShowsStandaloneAlertButtons(AccessoryKind kind)
    {
        return !ShowsPlaySound(kind);
    }
}
