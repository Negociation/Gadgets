using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class AutoWizardPolicy
{
    public static bool IsCompatible(string? deviceName, bool isBluetoothAudio = false)
    {
        return NokiaAccessoryCatalog.Resolve(deviceName).Kind != AccessoryKind.Unknown || isBluetoothAudio;
    }

    public static bool ShouldLaunch(
        bool settingEnabled,
        bool isConnected,
        bool oobeCompleted,
        bool hidden,
        string? deviceName,
        bool isBluetoothAudio = false)
    {
        return settingEnabled
            && isConnected
            && !oobeCompleted
            && !hidden
            && IsCompatible(deviceName, isBluetoothAudio);
    }
}
