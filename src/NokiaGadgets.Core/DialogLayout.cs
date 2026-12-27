namespace NokiaGadgets.Core;

public static class DialogLayout
{
    public const double DesktopMinWidth = 320;
    public const double DesktopMaxWidth = 548;
    public const double MobileMinWidth = 280;
    public const double MobilePreferredMaxWidth = 360;
    public const double MobileHorizontalInset = 24;

    public static double ResolveMaxWidth(double hostWidth, bool isDesktop)
    {
        if (isDesktop)
        {
            return DesktopMaxWidth;
        }

        if (hostWidth <= 0)
        {
            return MobilePreferredMaxWidth;
        }

        var available = hostWidth - MobileHorizontalInset;
        if (available <= 0)
        {
            return MobilePreferredMaxWidth;
        }

        return Math.Min(MobilePreferredMaxWidth, available);
    }

    public static double ResolveMinWidth(double hostWidth, bool isDesktop)
    {
        if (isDesktop)
        {
            return DesktopMinWidth;
        }

        return Math.Min(MobileMinWidth, ResolveMaxWidth(hostWidth, isDesktop: false));
    }
}
