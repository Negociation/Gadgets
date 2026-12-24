using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class TreasureTagConnectionPolicy
{
    public static bool ShouldMaintain(AccessoryKind kind, bool manuallyDisconnected, bool disconnectPending)
    {
        return TreasureTagGattListenPolicy.ShouldListen(kind)
            && !manuallyDisconnected
            && !disconnectPending;
    }
}
