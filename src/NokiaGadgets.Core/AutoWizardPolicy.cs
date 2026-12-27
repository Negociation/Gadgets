using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class AutoWizardPolicy
{
    public static bool IsCompatible(string? deviceName, bool isBluetoothAudio = false)
    {
        return NokiaAccessoryCatalog.Resolve(deviceName).Kind != AccessoryKind.Unknown || isBluetoothAudio;
    }

    // A restored Bluetooth device is a new entry and starts setup again, including generic accessories.
    public static bool ShouldLaunchRestored(
        bool settingEnabled,
        ConnectedDevice device,
        bool oobeCompleted,
        bool hidden)
    {
        return settingEnabled
            && device.IsConnected
            && !oobeCompleted
            && !hidden
            && ConnectedDevice.IsBluetoothAddress(device.BluetoothAddress);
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
