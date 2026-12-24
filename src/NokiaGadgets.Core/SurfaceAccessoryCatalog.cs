using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class SurfaceAccessoryCatalog
{
    public static bool IsPen(AccessoryKind kind)
    {
        return kind is AccessoryKind.SurfaceSlimPen2
            or AccessoryKind.SurfaceSlimPen
            or AccessoryKind.SurfacePen
            or AccessoryKind.SurfaceHub2Pen;
    }

    public static bool IsMouse(AccessoryKind kind)
    {
        return kind is AccessoryKind.SurfaceArcMouse
            or AccessoryKind.SurfacePrecisionMouse
            or AccessoryKind.SurfaceMobileMouse
            or AccessoryKind.SurfaceMouse;
    }

    public static bool IsKeyboard(AccessoryKind kind)
    {
        return kind is AccessoryKind.SurfaceKeyboard
            or AccessoryKind.SurfaceErgonomicKeyboard
            or AccessoryKind.SurfaceKeyboardFingerprint;
    }

    public static bool IsSurfaceAccessory(AccessoryKind kind)
    {
        return IsPen(kind)
            || kind is AccessoryKind.SurfaceArcMouse
            or AccessoryKind.SurfacePrecisionMouse
            or AccessoryKind.SurfaceMobileMouse
            or AccessoryKind.SurfaceMouse
            or AccessoryKind.SurfaceKeyboard
            or AccessoryKind.SurfaceErgonomicKeyboard
            or AccessoryKind.SurfaceKeyboardFingerprint;
    }

    public static bool ReadsDeviceInformation(AccessoryKind kind)
    {
        return IsSurfaceAccessory(kind);
    }

    public static bool HasBleGattBattery(AccessoryKind kind)
    {
        return kind is AccessoryKind.SurfaceSlimPen2
            or AccessoryKind.SurfaceSlimPen
            or AccessoryKind.SurfaceArcMouse
            or AccessoryKind.SurfacePrecisionMouse
            or AccessoryKind.SurfaceMobileMouse
            or AccessoryKind.SurfaceMouse
            or AccessoryKind.SurfaceKeyboard
            or AccessoryKind.SurfaceErgonomicKeyboard
            or AccessoryKind.SurfaceKeyboardFingerprint;
    }
}
