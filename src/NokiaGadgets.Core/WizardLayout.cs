using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class WizardLayoutPlan
{
    public WizardLayoutPlan(
        bool isExtended,
        int imageColumn,
        int textColumn,
        bool pinsImageToScreenCorner,
        double imageBottomInsetRatio,
        double imageBottomMargin,
        bool maximizesSideImage,
        bool centersSideImage,
        double sideImageMaxSize)
    {
        IsExtended = isExtended;
        ImageColumn = imageColumn;
        TextColumn = textColumn;
        PinsImageToScreenCorner = pinsImageToScreenCorner;
        ImageBottomInsetRatio = imageBottomInsetRatio;
        ImageBottomMargin = imageBottomMargin;
        MaximizesSideImage = maximizesSideImage;
        CentersSideImage = centersSideImage;
        SideImageMaxSize = sideImageMaxSize;
    }

    public bool IsExtended { get; }

    public int ImageColumn { get; }

    public int TextColumn { get; }

    public bool PinsImageToScreenCorner { get; }

    public double ImageBottomInsetRatio { get; }

    public double ImageBottomMargin { get; }

    public bool MaximizesSideImage { get; }

    public bool CentersSideImage { get; }

    public double SideImageMaxSize { get; }
}

public static class WizardLayout
{
    public const double MyrskyArtWidth = 1024;

    public const double MyrskyArtHeight = 832;

    public const double MyrskyArtOpaqueBottom = 767;

    public const double CompactImageBottomMargin = 16;

    public const double WideImageBottomMargin = 50;

    public const double WideImageBottomMarginBreakpoint = 500;

    public const double TreasureTagSideImageMaxSize = 360;

    public static bool ScrollsFormWhenViewportIsShort => true;

    public static WizardLayoutPlan For(AccessoryKind kind, double windowWidth)
    {
        var isExtended = ContentLayout.IsExtended(windowWidth);
        var imageBottomMargin = ResolveImageBottomMargin(kind, windowWidth, isExtended);
        if (!isExtended)
        {
            return new WizardLayoutPlan(
                isExtended: false,
                imageColumn: 0,
                textColumn: 0,
                pinsImageToScreenCorner: false,
                imageBottomInsetRatio: 0,
                imageBottomMargin,
                maximizesSideImage: false,
                centersSideImage: false,
                sideImageMaxSize: 0);
        }

        var pinsImageToScreenCorner = kind == AccessoryKind.WirelessCharger;
        var centersSideImage = CentersTreasureTagSideImage(kind);
        return new WizardLayoutPlan(
            isExtended: true,
            imageColumn: 0,
            textColumn: 1,
            pinsImageToScreenCorner,
            pinsImageToScreenCorner
                ? (MyrskyArtHeight - MyrskyArtOpaqueBottom) / MyrskyArtHeight
                : 0,
            imageBottomMargin,
            maximizesSideImage: false,
            centersSideImage,
            centersSideImage ? TreasureTagSideImageMaxSize : 0);
    }

    private static bool CentersTreasureTagSideImage(AccessoryKind kind)
    {
        return kind == AccessoryKind.TreasureTag
            || kind == AccessoryKind.TreasureTagMini
            || kind == AccessoryKind.Valora;
    }

    private static double ResolveImageBottomMargin(AccessoryKind kind, double windowWidth, bool isExtended)
    {
        if (kind == AccessoryKind.WirelessCharger && windowWidth > WideImageBottomMarginBreakpoint)
        {
            return WideImageBottomMargin;
        }

        return isExtended ? 0 : CompactImageBottomMargin;
    }
}
