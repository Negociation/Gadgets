using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class AccessoryChangeNotice
{
    public AccessoryChangeNotice(string bluetoothAddress, string name, bool isConnected, int? batteryPercent)
    {
        BluetoothAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        Name = name ?? string.Empty;
        IsConnected = isConnected;
        BatteryPercent = batteryPercent;
    }

    public string BluetoothAddress { get; }

    public string Name { get; }

    public bool IsConnected { get; }

    public int? BatteryPercent { get; }

    public ConnectedDevice ToConnectedDevice()
    {
        return ConnectedDevice.Create(BluetoothAddress, Name, IsConnected, BatteryPercent);
    }
}
