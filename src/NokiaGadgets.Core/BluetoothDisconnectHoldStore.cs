namespace NokiaGadgets.Core;

public static class BluetoothDisconnectHoldStore
{
    public static void Add(string folder, string bluetoothAddress)
    {
        BluetoothAddressSetStore.Add(folder, LocalSettingsConstants.BluetoothDisconnectHoldFileName, bluetoothAddress);
    }

    public static void Remove(string folder, string bluetoothAddress)
    {
        BluetoothAddressSetStore.Remove(folder, LocalSettingsConstants.BluetoothDisconnectHoldFileName, bluetoothAddress);
    }

    public static bool Contains(string folder, string bluetoothAddress)
    {
        return BluetoothAddressSetStore.Contains(folder, LocalSettingsConstants.BluetoothDisconnectHoldFileName, bluetoothAddress);
    }
}
