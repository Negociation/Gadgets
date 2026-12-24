using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public readonly struct TreasureTagListingTileLayout
{
    public TreasureTagListingTileLayout(bool showsMute, double muteTop, double batteryTop, double batteryLeft)
    {
        ShowsMute = showsMute;
        MuteTop = muteTop;
        BatteryTop = batteryTop;
        BatteryLeft = batteryLeft;
    }

    public bool ShowsMute { get; }

    public double MuteTop { get; }

    public double BatteryTop { get; }

    public double BatteryLeft { get; }
}

public static class TreasureTagMuteChrome
{
    public const string ActiveGlyph = "\uEA8F";

    public const string MutedGlyph = "\uE7ED";

    public const double ListingChromeLeft = 12;

    public const double ListingMuteTop = 12;

    public const double ListingMuteFontSize = 14;

    public const double ListingBatteryFontSize = 20;

    public const double ListingMuteGlyphWidth = ListingMuteFontSize;

    public const double ListingBatteryBesideMuteLeft = ListingChromeLeft + ListingMuteGlyphWidth + 8;

    public static bool AppliesTo(AccessoryKind kind)
    {
        return kind is AccessoryKind.TreasureTag or AccessoryKind.Valora;
    }

    public static bool AppliesTo(string? iconKey)
    {
        return iconKey is "treasure-tag" or "valora";
    }

    public static bool IsMuted(string? storedValue)
    {
        return DeviceNotificationToggle.IsOn(storedValue);
    }

    public static string GlyphFor(bool isMuted)
    {
        return isMuted ? MutedGlyph : ActiveGlyph;
    }

    public static byte LinkLossAlertLevel(bool isMuted)
    {
        return isMuted ? (byte)0 : (byte)2;
    }

    public static TreasureTagListingTileLayout ListingTileLayout(AccessoryKind kind, bool isConnected)
    {
        if (AppliesTo(kind) && isConnected)
        {
            return new TreasureTagListingTileLayout(
                true,
                ListingMuteTop,
                ListingMuteTop,
                ListingBatteryBesideMuteLeft);
        }

        return new TreasureTagListingTileLayout(false, ListingMuteTop, ListingMuteTop, ListingChromeLeft);
    }
}
