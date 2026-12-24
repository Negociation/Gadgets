namespace NokiaGadgets.Core;

public static class SurfacePalette
{
    public const string DisabledBox = "#FF333333";

    public const string DetailBox = "#FF333333";

    public const string AddDeviceBox = "#E63A3A3A";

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
