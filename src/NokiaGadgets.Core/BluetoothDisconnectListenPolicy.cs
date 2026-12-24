namespace NokiaGadgets.Core;

public static class BluetoothDisconnectListenPolicy
{
    public static bool ShouldListen(bool disconnectPending, bool isConnected)
    {
        return isConnected && !disconnectPending;
    }

    public static bool ShouldClearRequest(bool isConnected)
    {
        return !isConnected;
    }

    public static bool IsDisconnected(bool bleConnected, bool classicConnected)
    {
        return !bleConnected && !classicConnected;
    }
}
