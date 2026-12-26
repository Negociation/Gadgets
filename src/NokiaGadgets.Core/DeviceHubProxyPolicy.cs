namespace NokiaGadgets.Core;

public static class DeviceHubProxyPolicy
{
    public static bool ShouldSkipLocalRadioRead(bool useModernClient)
    {
        return useModernClient;
    }

    public static bool ShouldAttachOpenGatt(bool useModernClient, bool isConnected, int? currentBattery)
    {
        return useModernClient && isConnected && currentBattery is null;
    }

    public static bool ShouldFallbackClassicRfcomm(bool isConnected, int? currentBattery)
    {
        return isConnected && currentBattery is null;
    }
}
