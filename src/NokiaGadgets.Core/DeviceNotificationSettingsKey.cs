using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceNotificationSettingsKey
{
    public static string For(string bluetoothAddress, string optionId)
    {
        return "device:" + ConnectedDevice.NormalizeAddress(bluetoothAddress) + ":" + optionId;
    }
}
