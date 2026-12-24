namespace NokiaGadgets.Core;

public sealed class BluetoothDisconnectPlan
{
    public BluetoothDisconnectPlan(bool disconnectBle, bool disconnectClassic)
    {
        DisconnectBle = disconnectBle;
        DisconnectClassic = disconnectClassic;
    }

    public bool DisconnectBle { get; }

    public bool DisconnectClassic { get; }

    public static BluetoothDisconnectPlan For(bool bleConnected, bool classicConnected)
    {
        return new BluetoothDisconnectPlan(bleConnected, classicConnected);
    }
}
