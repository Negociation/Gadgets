using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class ListingTileIcon
{
    public static string UriFor(string iconKey)
    {
        return UriFor(iconKey, TreasureTagReminderIconKind.Default);
    }

    public static string UriFor(
        string iconKey,
        TreasureTagReminderIconKind reminderKind,
        string? customUri = null)
    {
        if (string.IsNullOrWhiteSpace(iconKey) || iconKey == "add-device")
        {
            return "ms-appx:///Assets/Devices/add-device.png";
        }

        if (TreasureTagComposedIcon.AppliesTo(iconKey))
        {
            return TreasureTagComposedIcon.BaseUriForLiveTile(iconKey);
        }

        if (HasSquareTile(iconKey))
        {
            return "ms-appx:///Assets/Devices/Tiles/" + iconKey + ".png";
        }

        return UriForHero(iconKey);
    }

    public static string UriForHero(string iconKey)
    {
        if (string.IsNullOrWhiteSpace(iconKey) || iconKey == "add-device")
        {
            return "ms-appx:///Assets/Devices/add-device.png";
        }

        if (TreasureTagComposedIcon.AppliesTo(iconKey))
        {
            return TreasureTagComposedIcon.BaseUriForHero(iconKey);
        }

        if (HasDeviceArt(iconKey))
        {
            return "ms-appx:///Assets/Devices/" + iconKey + ".png";
        }

        return "ms-appx:///Assets/Devices/generic-bluetooth.png";
    }

    public static string UriForCompactBar(string iconKey)
    {
        return UriForList(iconKey);
    }

    public static string UriForList(string iconKey)
    {
        return UriForList(iconKey, TreasureTagReminderIconKind.Default);
    }

    public static string UriForList(
        string iconKey,
        TreasureTagReminderIconKind reminderKind,
        string? customUri = null)
    {
        if (string.IsNullOrWhiteSpace(iconKey) || iconKey == "add-device")
        {
            return "ms-appx:///Assets/Devices/add-device.png";
        }

        if (TreasureTagComposedIcon.AppliesTo(iconKey))
        {
            return TreasureTagComposedIcon.BaseUriForListing(iconKey);
        }

        if (HasListIcon(iconKey))
        {
            return "ms-appx:///Assets/Devices/List/" + iconKey + ".png";
        }

        return "ms-appx:///Assets/Devices/List/generic-bluetooth.png";
    }

    public static bool HasListIcon(string iconKey)
    {
        return iconKey is
            "guru" or
            "md12" or
            "kuikka" or
            "jbl-playup" or
            "angel" or
            "peltori" or
            "jbl-powerup" or
            "jbl" or
            "w820bt" or
            "treasure-tag" or
            "treasure-tag-mini" or
            "valora" or
            "myrsky" or
            "dt910" or
            "generic-bluetooth" or
            "pisa" or
            "murano" or
            "munchkin" or
            "lulu" or
            "tag" or
            "generic-audio-bt-mic" or
            "generic-audio-bt" or
            "generic-audio-mic" or
            "generic-audio" or
            "xbox-bt";
    }

    public static bool HasSquareTile(string iconKey)
    {
        return iconKey is
            "guru" or
            "md12" or
            "kuikka" or
            "jbl-playup" or
            "angel" or
            "peltori" or
            "jbl-powerup" or
            "jbl" or
            "w820bt" or
            "treasure-tag" or
            "treasure-tag-mini" or
            "valora" or
            "myrsky" or
            "dt910" or
            "generic-bluetooth" or
            "slim-pen" or
            "slim-pen-2" or
            "generic-audio-bt-mic" or
            "generic-audio-bt" or
            "generic-audio-mic" or
            "generic-audio" or
            "xbox-bt";
    }

    public static bool HasDeviceArt(string iconKey)
    {
        return iconKey is
            "guru" or
            "md12" or
            "kuikka" or
            "jbl-playup" or
            "angel" or
            "peltori" or
            "jbl-powerup" or
            "jbl" or
            "w820bt" or
            "treasure-tag" or
            "treasure-tag-mini" or
            "valora" or
            "myrsky" or
            "dt910" or
            "cr200" or
            "generic-bluetooth" or
            "bh121" or
            "bh907" or
            "bh940" or
            "bh222" or
            "wireless-charger" or
            "treasure-tag-plus" or
            "generic-audio-bt-mic" or
            "generic-audio-bt" or
            "generic-audio-mic" or
            "generic-audio" or
            "xbox-bt";
    }
}
