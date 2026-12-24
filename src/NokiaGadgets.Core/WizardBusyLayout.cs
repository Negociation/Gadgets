using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class WizardBusyLayout
{
    public const double RingSize = 50;

    public const double CompactBusyRingTopMarginDefault = 8;

    public const double TreasureTagCompactBusyRingExtraMargin = 20;

    public static WizardBusyRingPlacement PlacementFor(double windowWidth)
    {
        if (windowWidth > 0 && !ContentLayout.IsExtended(windowWidth))
        {
            return WizardBusyRingPlacement.BelowIcon;
        }

        return WizardBusyRingPlacement.RightForm;
    }

    public static double CompactBusyRingTopMargin(AccessoryKind kind)
    {
        if (kind == AccessoryKind.TreasureTag || kind == AccessoryKind.TreasureTagMini)
        {
            return CompactBusyRingTopMarginDefault + TreasureTagCompactBusyRingExtraMargin;
        }

        return CompactBusyRingTopMarginDefault;
    }
}
