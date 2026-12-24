namespace NokiaGadgets.Core;

public static class BluetoothManualDisconnectStore
{
    public static void Add(string folder, string bluetoothAddress)
    {
        BluetoothAddressSetStore.Add(folder, LocalSettingsConstants.BluetoothManualDisconnectFileName, bluetoothAddress);
    }

    public static void Remove(string folder, string bluetoothAddress)
    {
        BluetoothAddressSetStore.Remove(folder, LocalSettingsConstants.BluetoothManualDisconnectFileName, bluetoothAddress);
    }

    public static bool Contains(string folder, string bluetoothAddress)
    {
        return BluetoothAddressSetStore.Contains(folder, LocalSettingsConstants.BluetoothManualDisconnectFileName, bluetoothAddress);
    }
}
