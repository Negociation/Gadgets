namespace NokiaGadgets.Core;

public sealed class PairingContentPlacement
{
    public PairingContentPlacement(double top, double bottom, bool requiresScroll)
    {
        Top = top;
        Bottom = bottom;
        RequiresScroll = requiresScroll;
    }

    public double Top { get; }

    public double Bottom { get; }

    public bool RequiresScroll { get; }
}

public static class PairingContentLayout
{
    public const double MinVerticalMargin = 40;

    public const double HorizontalPadding = 32;

    public static PairingContentPlacement Place(double viewportHeight, double contentHeight)
    {
        var safeViewport = viewportHeight < 0 ? 0 : viewportHeight;
        var safeContent = contentHeight < 0 ? 0 : contentHeight;
        var remaining = safeViewport - safeContent;
        var centeredMargin = remaining / 2;
        if (centeredMargin >= MinVerticalMargin)
        {
            return new PairingContentPlacement(centeredMargin, centeredMargin, requiresScroll: false);
        }

        return new PairingContentPlacement(MinVerticalMargin, MinVerticalMargin, requiresScroll: true);
    }
}
