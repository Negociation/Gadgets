namespace NokiaGadgets.Core;

public enum ExpandableBoxSeparatorSurface
{
    ScreenBackground
}

public static class ExpandableBoxLayout
{
    public const double SeparatorThickness = 1;

    public const double SeparatorHorizontalInset = 0;

    public const ExpandableBoxSeparatorSurface SeparatorSurface =
        ExpandableBoxSeparatorSurface.ScreenBackground;

    public static bool ShowsHeaderSeparator(bool isExpanded)
    {
        return isExpanded;
    }
}
