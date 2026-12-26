namespace NokiaGadgets.Core;

public static class SettingsLayout
{
    public static bool HidesToggleLabels(double windowWidth)
    {
        return IsCompact(windowWidth);
    }

    public static bool StacksChoiceBelowCopy(double windowWidth)
    {
        return StacksControlBelowCopy(windowWidth);
    }

    public static bool StacksControlBelowCopy(double windowWidth)
    {
        return IsCompact(windowWidth);
    }

    private static bool IsCompact(double windowWidth)
    {
        return windowWidth > 0 && windowWidth < ShellLayout.MinWindowWidth;
    }
}
