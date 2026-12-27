namespace NokiaGadgets.Core;

public static class ShellLayout
{
    public const double PaneCloseBreakpoint = 500;
    public const double CompactPaneBreakpoint = 800;
    public const double SearchPaneBreakpoint = 800;
    public const double OpenPaneLength = 280;
    public const double MinWindowWidth = 500;
    public const double MinWindowHeight = 320;
    public const double MobileContentTopMargin = -20;

    public const bool PlacesSettingsInPaneFooter = true;

    public static bool IsPaneOpen(double windowWidth)
    {
        return windowWidth >= CompactPaneBreakpoint;
    }

    public static bool UsesOverlayPane(double windowWidth)
    {
        return windowWidth > 0 && windowWidth < CompactPaneBreakpoint;
    }

    public static bool UsesCompactPane(double windowWidth)
    {
        return windowWidth >= PaneCloseBreakpoint && windowWidth < CompactPaneBreakpoint;
    }

    public static bool UsesMinimalPane(double windowWidth)
    {
        return windowWidth > 0 && windowWidth < PaneCloseBreakpoint;
    }

    public static bool ShowsTitleBarMenuButton(double windowWidth)
    {
        return UsesMinimalPane(windowWidth);
    }

    public static bool ShowsTitleBarLogo(double windowWidth)
    {
        return !UsesMinimalPane(windowWidth);
    }

    public static bool ShowsTitleBarSearch(double windowWidth)
    {
        return windowWidth <= 0 || windowWidth >= SearchPaneBreakpoint;
    }

    public static bool ShowsPaneSearch(double windowWidth)
    {
        return windowWidth > 0 && windowWidth < SearchPaneBreakpoint;
    }

    public static bool ShowsSearchIcon(double windowWidth, bool isPaneOpen)
    {
        return ShowsPaneSearchIcon(windowWidth, isPaneOpen);
    }

    public static bool ShowsPaneSearchIcon(double windowWidth, bool isPaneOpen)
    {
        return windowWidth > 0 && windowWidth < CompactPaneBreakpoint && !isPaneOpen;
    }

    public static bool ShowsTitleBarSearchIcon(double windowWidth, bool isPaneOpen)
    {
        return false;
    }

    public static bool ShowsTitleBarSearchBox(double windowWidth, bool isPaneOpen)
    {
        return ShowsTitleBarSearch(windowWidth) && (isPaneOpen || windowWidth >= SearchPaneBreakpoint);
    }

    public static bool ShowsPaneSearchBox(double windowWidth, bool isPaneOpen)
    {
        return isPaneOpen && ShowsPaneSearch(windowWidth);
    }
}
