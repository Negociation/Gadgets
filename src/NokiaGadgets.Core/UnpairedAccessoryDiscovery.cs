using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class UnpairedAccessoryDiscovery
{
    public static bool ShouldList(string? deviceName, bool isBluetoothAudio = false)
    {
        return AutoWizardPolicy.IsCompatible(deviceName, isBluetoothAudio);
    }
}
