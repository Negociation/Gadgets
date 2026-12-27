using System;

namespace NokiaGadgets.Core;

public static class ListingLayout
{
    public const double ListRowHeight = 68;

    public const double ListIconSize = 40;

    public const double ListBatteryGlyphFontSize = 18;

    public const double ListBatteryTextFontSize = 12;

    public const double ListPadding = 0;

    public const double ScrollBottomPadding = 24;

    public const double MinimumListingViewport = 160;

    public const double ListItemTopMargin = 4;

    public const double DesktopListBreakpoint = 800;

    public const double DeviceListBreakpoint = 500;

    public const double TileMargin = 6;

    public const int TileTitleMaxLines = 1;

    public const int TileDescriptionMaxLines = 1;

    public const double TileContainerMargin = 0;

    public const int MaxTileColumns = 4;

    public static double TileSlotWidth => TileLayout.MaxSize + (TileMargin * 2);

    public static double MaxTileContentWidth => TileSlotWidth * MaxTileColumns;

    public static double ListItemSlotHeight => ListRowHeight + ListItemTopMargin;

    public static bool UsesList(double windowWidth, bool isDesktop)
    {
        var breakpoint = isDesktop ? DesktopListBreakpoint : DeviceListBreakpoint;
        return windowWidth > 0 && windowWidth < breakpoint;
    }

    public static bool ChainsHeaderWithListing(double contentHeight, double windowWidth)
    {
        if (windowWidth > 0 && windowWidth < DeviceListBreakpoint)
        {
            return true;
        }

        return contentHeight > 0 && contentHeight < DeviceListBreakpoint;
    }

    public static bool ShowsReminderOverlay(bool usesList)
    {
        return !usesList;
    }

    public static bool ShowsOverflowWithoutHover(double windowWidth, bool isDesktop)
    {
        return UsesList(windowWidth, isDesktop);
    }

    public static bool RendersItemsOneBelowAnother(double windowWidth, bool isDesktop)
    {
        return UsesList(windowWidth, isDesktop);
    }

    public static int ResolveItemColumnCount(double windowWidth, bool isDesktop, double availableWidth)
    {
        if (RendersItemsOneBelowAnother(windowWidth, isDesktop) || availableWidth <= 0)
        {
            return 1;
        }

        var columns = Math.Max(1, (int)(availableWidth / TileSlotWidth));
        return Math.Min(MaxTileColumns, columns);
    }
}
