namespace NokiaGadgets.Core;

public static class TileLayout
{
    public const double CornerRadius = 3;

    public const double MaxSize = 200;

    public const double ListingIconInset = 0;

    public const double AddDeviceListingIconSize = 88;

    public const double AddDeviceListingPadding = 12;

    public const double AddDeviceListingContentOffset = 18;

    public static double ResolveSize(double availableSize)
    {
        if (availableSize <= 0)
        {
            return 0;
        }

        return Math.Min(MaxSize, availableSize);
    }

    public static double ListingIconSize(double tileSize)
    {
        if (tileSize <= 0)
        {
            return 0;
        }

        return Math.Max(0, tileSize - (ListingIconInset * 2));
    }
}
