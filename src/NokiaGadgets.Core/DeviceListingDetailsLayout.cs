namespace NokiaGadgets.Core;

public readonly struct DeviceListingDetailsIcon
{
    public DeviceListingDetailsIcon(string uri, double width, double height)
    {
        Uri = uri;
        Width = width;
        Height = height;
    }

    public string Uri { get; }

    public double Width { get; }

    public double Height { get; }
}

public static class DeviceListingDetailsLayout
{
    public const double IconSize = 72;

    public const double GenericIconSize = 112;

    public static DeviceListingDetailsIcon Resolve(string iconKey)
    {
        if (UsesGenericGlyph(iconKey))
        {
            return new DeviceListingDetailsIcon(
                ListingTileIcon.UriForList(iconKey),
                GenericIconSize,
                GenericIconSize);
        }

        return new DeviceListingDetailsIcon(
            ListingTileIcon.UriForHero(iconKey),
            IconSize,
            IconSize);
    }

    private static bool UsesGenericGlyph(string iconKey)
    {
        if (string.IsNullOrWhiteSpace(iconKey))
        {
            return false;
        }

        return iconKey.StartsWith("generic-", StringComparison.OrdinalIgnoreCase)
            || string.Equals(iconKey, "slim-pen", StringComparison.OrdinalIgnoreCase)
            || string.Equals(iconKey, "slim-pen-2", StringComparison.OrdinalIgnoreCase)
            || !ListingTileIcon.HasDeviceArt(iconKey);
    }
}
