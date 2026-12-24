using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceViewModelCatalog
{
    public static DeviceViewModelFamily For(AccessoryKind kind)
    {
        if (SurfaceAccessoryCatalog.IsSurfaceAccessory(kind))
        {
            return DeviceViewModelFamily.SurfaceAccessory;
        }

        if (TreasureTagCustomizeChrome.IsTreasureTagFamily(kind))
        {
            return DeviceViewModelFamily.TreasureTag;
        }

        if (kind == AccessoryKind.WirelessCharger)
        {
            return DeviceViewModelFamily.WirelessCharger;
        }

        switch (kind)
        {
            case AccessoryKind.Bh121:
            case AccessoryKind.Md12:
            case AccessoryKind.Bh907:
            case AccessoryKind.Bh940:
            case AccessoryKind.Bh222:
            case AccessoryKind.JblPlayUp:
            case AccessoryKind.JblPowerUp:
            case AccessoryKind.W820Bt:
                return DeviceViewModelFamily.ClassicAudio;
            case AccessoryKind.JblPortable:
            case AccessoryKind.JblPartyBox:
            case AccessoryKind.JblHeadphones:
                return DeviceViewModelFamily.JblControl;
            case AccessoryKind.PairFreeHeadset:
                return DeviceViewModelFamily.PairFreeHeadset;
            default:
                return DeviceViewModelFamily.Generic;
        }
    }
}
