using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class SurfaceHidCatalog
{
    public const ushort MicrosoftVendorId = 0x045E;
    public const ushort Mouse2022ProductId = 2132;
    public const ushort Mouse895OroProductId = 2176;
    public const ushort Mouse1stGenProductId = 2329;
    public const ushort MouseArcProductId = 2354;
    public const ushort MouseMobileProductId = 2397;
    public const ushort MouseBtPrecisionProductId = 2081;
    public const ushort MouseUsbPrecisionProductId = 2082;
    public const ushort Keyboard2022ProductId = 2131;
    public const ushort Keyboard1stGenProductId = 2327;
    public const ushort KeyboardErgonomicProductId = 2071;
    public const ushort KeyboardWithFingerprintProductId = 2067;
    public const ushort SlimPen2SthProductId = 3280;

    public const ushort DigitizerUsagePage = 0xFF0D;
    public const ushort PenPressureCurveUsage = 0x0107;
    public const ushort DigitizerControlUsage = 0x011C;
    public const ushort MouseKeyboardUsagePage = 0xFF07;
    public const ushort MouseConfigurationUsage = 0x0092;
    public const ushort KeyboardConfigurationUsage = 0x0082;

    public static bool IsConfigurableMouse(ushort? productId)
    {
        return productId is Mouse2022ProductId or Mouse895OroProductId;
    }

    public static bool IsConfigurableKeyboard(ushort? productId)
    {
        return productId == Keyboard2022ProductId;
    }

    public static bool SupportsMouseKeyboardCenter(AccessoryKind kind)
    {
        return kind is AccessoryKind.SurfaceArcMouse
            or AccessoryKind.SurfacePrecisionMouse
            or AccessoryKind.SurfaceMobileMouse;
    }

    public static byte[] CreateResetReport()
    {
        return new byte[] { 36, 46, 1, 0 };
    }
}
