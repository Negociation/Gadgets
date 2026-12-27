namespace NokiaGadgets.Core;

public static class DeviceHubRadioProxy
{
    public const string ControllerClsid = "101C5B9F-C6F7-41C4-815B-69AAC1ECA0A9";
    public const string RadioControllerIid = "BB431756-4878-46C3-A8FC-EC95FF2DF54D";

    // IUnknown occupies slots 0-2. Device Hub then has five methods before ConnectDevice.
    public const int ConnectDeviceSlot = 8;
    public const int DisconnectDeviceSlot = 9;

    public static bool UsesOemRadioController(bool isDesktop)
    {
        return !isDesktop;
    }
}
