namespace NokiaGadgets.Core;

public sealed class AutoWizardDeviceSnapshot
{
    public AutoWizardDeviceSnapshot(
        string bluetoothAddress,
        string name,
        bool isConnected,
        bool oobeCompleted,
        bool hidden,
        bool isBluetoothAudio = false)
    {
        BluetoothAddress = bluetoothAddress ?? string.Empty;
        Name = name ?? string.Empty;
        IsConnected = isConnected;
        OobeCompleted = oobeCompleted;
        Hidden = hidden;
        IsBluetoothAudio = isBluetoothAudio;
    }

    public string BluetoothAddress { get; }

    public string Name { get; }

    public bool IsConnected { get; }

    public bool OobeCompleted { get; }

    public bool Hidden { get; }

    public bool IsBluetoothAudio { get; }
}
