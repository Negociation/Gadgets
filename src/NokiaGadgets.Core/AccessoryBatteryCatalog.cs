using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class AccessoryBatteryCatalog
{
    public static bool HasAccessoryBattery(AccessoryKind kind)
    {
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
            case AccessoryKind.TreasureTag:
            case AccessoryKind.TreasureTagMini:
            case AccessoryKind.Valora:
            case AccessoryKind.SurfaceSlimPen2:
            case AccessoryKind.SurfaceSlimPen:
            case AccessoryKind.SurfacePen:
            case AccessoryKind.SurfaceHub2Pen:
            case AccessoryKind.SurfaceArcMouse:
            case AccessoryKind.SurfacePrecisionMouse:
            case AccessoryKind.SurfaceMobileMouse:
            case AccessoryKind.SurfaceMouse:
            case AccessoryKind.SurfaceKeyboard:
            case AccessoryKind.SurfaceErgonomicKeyboard:
            case AccessoryKind.SurfaceKeyboardFingerprint:
            case AccessoryKind.JblPortable:
            case AccessoryKind.JblPartyBox:
            case AccessoryKind.JblHeadphones:
            case AccessoryKind.PairFreeHeadset:
            case AccessoryKind.GenericAudioBluetooth:
                return true;
            default:
                return false;
        }
    }
}
