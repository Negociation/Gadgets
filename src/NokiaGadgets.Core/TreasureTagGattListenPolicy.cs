using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagGattListenPolicy
{
    public static bool ShouldListen(AccessoryKind kind)
    {
        return TreasureTagAlertPolicy.AppliesToFindPhone(kind)
            || TreasureTagAlertPolicy.AppliesToMotion(kind);
    }

    public static bool ShouldRetain(AccessoryKind kind, bool keyPressListening, bool motionListening)
    {
        if (!ShouldListen(kind))
        {
            return false;
        }

        if (TreasureTagAlertPolicy.AppliesToFindPhone(kind) && !keyPressListening)
        {
            return false;
        }

        if (TreasureTagAlertPolicy.AppliesToMotion(kind) && !motionListening)
        {
            return false;
        }

        return true;
    }
}

public sealed class TreasureTagSubscriptionState
{
    private int _disconnected;

    public bool IsStale => System.Threading.Volatile.Read(ref _disconnected) != 0;

    public void Observe(bool isConnected)
    {
        if (!isConnected)
        {
            System.Threading.Interlocked.Exchange(ref _disconnected, 1);
        }
    }

    public bool ShouldReplace(bool isConnected)
    {
        Observe(isConnected);
        return isConnected && IsStale;
    }
}
