using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class AccessoryGattBatteryPolicy
{
    public static bool ShouldQuery(bool monitorOwnsTreasure)
    {
        return !monitorOwnsTreasure;
    }

    public static bool IsMappedNokia(AccessoryKind kind)
    {
        switch (kind)
        {
            case AccessoryKind.Bh121:
            case AccessoryKind.Md12:
            case AccessoryKind.Bh907:
            case AccessoryKind.Bh940:
            case AccessoryKind.Bh222:
            case AccessoryKind.TreasureTag:
            case AccessoryKind.TreasureTagMini:
            case AccessoryKind.Valora:
            case AccessoryKind.WirelessCharger:
            case AccessoryKind.Dt910:
            case AccessoryKind.Cr200:
                return true;
            default:
                return false;
        }
    }

    public static bool UsesGenericBattery(ConnectedDevice device)
    {
        if (device is null || !ConnectedDevice.IsBluetoothAddress(device.BluetoothAddress))
        {
            return false;
        }

        return UsesGenericBattery(device.BluetoothAddress, NokiaAccessoryCatalog.Resolve(device));
    }

    public static bool UsesGenericBattery(string address, AccessoryProfile profile)
    {
        return ConnectedDevice.IsBluetoothAddress(address)
            && profile.Transport != AccessoryTransport.Nfc
            && profile.Transport != AccessoryTransport.Wired
            && profile.Kind != AccessoryKind.GenericAudioWired
            && !IsMappedNokia(profile.Kind);
    }
}
