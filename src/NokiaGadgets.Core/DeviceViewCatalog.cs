using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceViewCatalog
{
    public static DeviceViewFamily For(AccessoryKind kind)
    {
        if (SurfaceAccessoryCatalog.IsPen(kind))
        {
            return DeviceViewFamily.SurfacePen;
        }

        if (SurfaceAccessoryCatalog.IsMouse(kind))
        {
            return DeviceViewFamily.SurfaceMouse;
        }

        if (SurfaceAccessoryCatalog.IsKeyboard(kind))
        {
            return DeviceViewFamily.SurfaceKeyboard;
        }

        if (TreasureTagCustomizeChrome.IsTreasureTagFamily(kind))
        {
            return DeviceViewFamily.TreasureTag;
        }

        if (kind == AccessoryKind.WirelessCharger)
        {
            return DeviceViewFamily.WirelessCharger;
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
                return DeviceViewFamily.ClassicAudio;
            case AccessoryKind.JblPortable:
            case AccessoryKind.JblPartyBox:
            case AccessoryKind.JblHeadphones:
                return DeviceViewFamily.JblControl;
            case AccessoryKind.PairFreeHeadset:
                return DeviceViewFamily.PairFreeHeadset;
            default:
                return DeviceViewFamily.Generic;
        }
    }

    public static string FolderName(DeviceViewFamily family)
    {
        return family switch
        {
            DeviceViewFamily.SurfacePen => "SurfacePen",
            DeviceViewFamily.SurfaceMouse => "SurfaceMouse",
            DeviceViewFamily.SurfaceKeyboard => "SurfaceKeyboard",
            DeviceViewFamily.TreasureTag => "TreasureTag",
            DeviceViewFamily.WirelessCharger => "WirelessCharger",
            DeviceViewFamily.ClassicAudio => "ClassicAudio",
            DeviceViewFamily.JblControl => "JblControl",
            DeviceViewFamily.PairFreeHeadset => "PairFreeHeadset",
            _ => "Generic"
        };
    }

    public static string FolderPath(AccessoryKind kind)
    {
        return "Views/" + FolderName(For(kind));
    }
}
