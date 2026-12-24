using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class UnpairedAccessory
{
    public UnpairedAccessory(string deviceId, string bluetoothAddress, string name, bool isBluetoothAudio = false)
    {
        DeviceId = deviceId ?? string.Empty;
        BluetoothAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        Name = name ?? string.Empty;
        IsBluetoothAudio = isBluetoothAudio;
        Kind = NokiaAccessoryCatalog.Resolve(
            ConnectedDevice.Create(
                BluetoothAddress,
                Name,
                isConnected: false,
                audioLink: isBluetoothAudio ? AudioLink.Bluetooth : AudioLink.None,
                hasMicrophone: isBluetoothAudio)).Kind;
    }

    public string DeviceId { get; }

    public string BluetoothAddress { get; }

    public string Name { get; }

    public AccessoryKind Kind { get; }

    public bool IsBluetoothAudio { get; }
}
