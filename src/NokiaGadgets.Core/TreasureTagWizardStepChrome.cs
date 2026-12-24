using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagWizardStepChrome
{
    public const double CompactTutorialImageMaxSize = 360;

    public const double CompactTreasureTagImageMaxWidth = 192;

    public const double CompactTreasureTagImageMaxHeight = 193;

    public const double CompactTreasureTagMiniImageMaxSize = 149;

    public const string CompactIconPickerPanelBackground = "#33FFFFFF";

    public const string CompactIconPickerTransparentBackground = "Transparent";

    public static bool ShowsCompactTutorialImage(bool showsIconPicker)
    {
        return true;
    }

    public static bool ShowsCompactIconPicker(bool showsIconPicker, bool isBusy)
    {
        return showsIconPicker && !isBusy;
    }

    public static double ResolveCompactTutorialImageMaxWidth(AccessoryKind kind)
    {
        if (kind == AccessoryKind.TreasureTag)
        {
            return CompactTreasureTagImageMaxWidth;
        }

        if (kind == AccessoryKind.TreasureTagMini)
        {
            return CompactTreasureTagMiniImageMaxSize;
        }

        return CompactTutorialImageMaxSize;
    }

    public static double ResolveCompactTutorialImageMaxHeight(AccessoryKind kind)
    {
        if (kind == AccessoryKind.TreasureTag)
        {
            return CompactTreasureTagImageMaxHeight;
        }

        if (kind == AccessoryKind.TreasureTagMini)
        {
            return CompactTreasureTagMiniImageMaxSize;
        }

        return CompactTutorialImageMaxSize;
    }

    public static string CompactIconPickerBackground(bool showsIconPicker)
    {
        return showsIconPicker
            ? CompactIconPickerTransparentBackground
            : CompactIconPickerPanelBackground;
    }
}
