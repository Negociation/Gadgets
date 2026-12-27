using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public enum BluetoothRadioAction
{
    Connect = 0,
    Disconnect = 1,
    ReleaseBle = 2,
    DisconnectRemovedDevice = 3
}

public sealed class BluetoothRadioCommand
{
    public BluetoothRadioCommand(string requestId, BluetoothRadioAction action, string bluetoothAddress)
    {
        RequestId = requestId ?? string.Empty;
        Action = action;
        BluetoothAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress);
    }

    public string RequestId { get; }

    public BluetoothRadioAction Action { get; }

    public string BluetoothAddress { get; }
}
