namespace NokiaGadgets.Core;

public static class ContentLayout
{
    public const double MaxContentWidth = 800;

    public const double ListingHorizontalPadding = 24;

    public const double PageHorizontalPadding = 24;

    public static double ResolvePageHorizontalPadding(double windowWidth)
    {
        return UsesCompactHorizontalChrome(windowWidth) ? 0 : PageHorizontalPadding;
    }

    public static double ResolveScreenHorizontalPadding(double windowWidth)
    {
        return UsesCompactHorizontalChrome(windowWidth) ? PageHorizontalPadding : 0;
    }

    public static double ResolveCenteredContentPadding(double windowWidth)
    {
        return ResolvePageHorizontalPadding(windowWidth) * 2;
    }

    private static bool UsesCompactHorizontalChrome(double windowWidth)
    {
        return windowWidth > 0 && windowWidth < ShellLayout.PaneCloseBreakpoint;
    }

    public static bool IsExtended(double windowWidth)
    {
        return windowWidth > MaxContentWidth;
    }

    public static double ResolveWidth(double availableWidth)
    {
        if (availableWidth <= 0)
        {
            return 0;
        }

        return Math.Min(MaxContentWidth, availableWidth);
    }

    public static double ResolveListingWidth(double availableWidth)
    {
        if (availableWidth <= 0)
        {
            return 0;
        }

        return Math.Min(ListingLayout.MaxTileContentWidth, availableWidth);
    }

    public static double ResolveListingInset(double viewportWidth)
    {
        if (viewportWidth <= 0)
        {
            return 0;
        }

        var paddedWidth = Math.Max(0, viewportWidth - (ListingHorizontalPadding * 2));
        var contentWidth = ResolveListingWidth(paddedWidth);
        var inset = (viewportWidth - contentWidth) / 2;
        return inset < ListingHorizontalPadding ? ListingHorizontalPadding : inset;
    }
}
