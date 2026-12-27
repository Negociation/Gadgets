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

    public static BluetoothDisconnectPlan For(bool bleConnected, bool classicConnected, bool deviceHubConnected)
    {
        // Device Hub can report a connection that WinRT does not expose on Windows 10 Mobile.
        var useOemFallback = deviceHubConnected && !bleConnected && !classicConnected;
        return new BluetoothDisconnectPlan(bleConnected, classicConnected || useOemFallback);
    }
}
