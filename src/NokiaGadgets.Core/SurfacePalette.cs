namespace NokiaGadgets.Core;

public static class SurfacePalette
{
    public const string DisabledBox = "#FF333333";

    public const string DetailBox = "#FF333333";

    public const string AddDeviceBox = "#E63A3A3A";

    public const byte MobileDetailGray = 0x26;
    public const byte MobileDisabledGray = 0x24;
    public const byte MobileAddDeviceGray = 0x2B;

    public static string MobileDetailBox => OpaqueGray(MobileDetailGray);
    public static string MobileDisabledBox => OpaqueGray(MobileDisabledGray);
    public static string MobileAddDeviceBox => OpaqueGray(MobileAddDeviceGray);

    private static string OpaqueGray(byte gray)
    {
        return "#FF" + gray.ToString("X2") + gray.ToString("X2") + gray.ToString("X2");
    }

    public static string? ForListingBox(bool isAddDevice, bool isConnected)
    {
        if (isAddDevice)
        {
            return AddDeviceBox;
        }

        if (isConnected)
        {
            return null;
        }

        return DisabledBox;
    }
}
