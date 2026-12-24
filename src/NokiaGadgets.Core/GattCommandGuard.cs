using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class GattCommandGuard
{
    public static bool IsForbidden(Guid characteristicUuid)
    {
        return characteristicUuid == NokiaUuids.SoftwareReset
            || characteristicUuid == NokiaUuids.MyrskyRestoreFactory;
    }
}
