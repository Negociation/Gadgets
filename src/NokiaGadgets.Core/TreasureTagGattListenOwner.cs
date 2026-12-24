namespace NokiaGadgets.Core;

public static class TreasureTagGattListenOwner
{
    public static bool MonitorOwnsListen(bool monitorAlive)
    {
        return monitorAlive;
    }

    public static bool ShouldUwpListen(bool monitorAlive)
    {
        return !monitorAlive;
    }
}
