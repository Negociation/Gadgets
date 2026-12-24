using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagComposedIcon
{
    public static bool AppliesTo(string? iconKey)
    {
        return iconKey is "treasure-tag" or "treasure-tag-mini" or "valora";
    }

    public static string BaseUriForListing(string? iconKey)
    {
        return "ms-appx:///Assets/Devices/List/" + iconKey + ".png";
    }

    public static string BaseUriForHero(string? iconKey)
    {
        return "ms-appx:///Assets/Devices/" + iconKey + ".png";
    }

    public static string BaseUriForLiveTile(string? iconKey)
    {
        return "ms-appx:///Assets/Devices/Tiles/" + iconKey + ".png";
    }

    public static string OverlayUri(
        TreasureTagReminderIconKind kind,
        string? customUri = null)
    {
        if (kind == TreasureTagReminderIconKind.Custom && !string.IsNullOrWhiteSpace(customUri))
        {
            return customUri!;
        }

        if (kind is TreasureTagReminderIconKind.Default or TreasureTagReminderIconKind.Custom)
        {
            return "ms-appx:///Assets/TreasureTag/List/Ic_TreasureTagDefault.png";
        }

        return "ms-appx:///Assets/TreasureTag/Picker/"
            + TreasureTagReminderIconCatalog.PickerAssetName(kind)
            + ".png";
    }

    public static string CustomRelativePath(string bluetoothAddress)
    {
        return "TreasureTagIcons/" + CompactAddress(bluetoothAddress) + ".png";
    }

    public static string UniqueCustomRelativePath(string bluetoothAddress, long stamp)
    {
        return "TreasureTagIcons/" + CompactAddress(bluetoothAddress) + "-" + stamp + ".png";
    }

    public static string CustomUri(string bluetoothAddress)
    {
        return "ms-appdata:///local/" + CustomRelativePath(bluetoothAddress);
    }

    public static string UniqueCustomUri(string bluetoothAddress, long stamp)
    {
        return "ms-appdata:///local/" + UniqueCustomRelativePath(bluetoothAddress, stamp);
    }

    public static bool IsCustomIconFile(string? fileName, string bluetoothAddress)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return false;
        }

        var prefix = CompactAddress(bluetoothAddress);
        return fileName!.Equals(prefix + ".png", StringComparison.OrdinalIgnoreCase)
            || (fileName.StartsWith(prefix + "-", StringComparison.OrdinalIgnoreCase)
                && fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase));
    }

    public static string LiveTileRelativePath(string bluetoothAddress)
    {
        return "TreasureTagTiles/" + CompactAddress(bluetoothAddress) + ".png";
    }

    public static string LiveTileUri(string bluetoothAddress)
    {
        return "ms-appdata:///local/" + LiveTileRelativePath(bluetoothAddress);
    }

    private static string CompactAddress(string bluetoothAddress)
    {
        return ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty);
    }
}
