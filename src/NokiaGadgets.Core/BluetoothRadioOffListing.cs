using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class BluetoothRadioOffListing
{
    public static ConnectedDevice Apply(ConnectedDevice device)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        if (!ConnectedDevice.IsBluetoothAddress(device.BluetoothAddress))
        {
            return device;
        }

        return device.WithConnection(isConnected: false);
    }
}
