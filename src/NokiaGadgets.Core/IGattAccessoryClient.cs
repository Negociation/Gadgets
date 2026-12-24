namespace NokiaGadgets.Core;

public interface IGattAccessoryClient
{
    Task<byte?> ReadByteAsync(string bluetoothAddress, Guid serviceUuid, Guid characteristicUuid);

    Task<byte[]?> ReadBytesAsync(string bluetoothAddress, Guid serviceUuid, Guid characteristicUuid);

    Task<string?> ReadStringAsync(string bluetoothAddress, Guid serviceUuid, Guid characteristicUuid);

    Task WriteByteAsync(
        string bluetoothAddress,
        Guid serviceUuid,
        Guid characteristicUuid,
        byte value,
        bool writeWithoutResponse);

    Task WriteBytesAsync(
        string bluetoothAddress,
        Guid serviceUuid,
        Guid characteristicUuid,
        byte[] payload,
        bool writeWithoutResponse);

    Task<byte[]?> ExchangeAsync(
        string bluetoothAddress,
        Guid serviceUuid,
        Guid writeCharacteristicUuid,
        Guid notifyCharacteristicUuid,
        byte[] payload,
        TimeSpan timeout);
}
