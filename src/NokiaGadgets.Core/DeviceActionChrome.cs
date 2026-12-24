namespace NokiaGadgets.Core;

public static class DeviceActionChrome
{
    public const string ConnectGlyph = "\uE702";

    public static string ButtonTitleKey(bool isConnected, bool isBusy)
    {
        if (isBusy)
        {
            return isConnected ? UiStringKeys.DeviceDisconnecting : UiStringKeys.DeviceConnecting;
        }

        return isConnected ? UiStringKeys.DeviceDisconnect : UiStringKeys.DeviceConnect;
    }
}
