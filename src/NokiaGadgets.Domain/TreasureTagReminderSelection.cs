namespace NokiaGadgets.Domain;

public sealed class TreasureTagReminderSelection
{
    public TreasureTagReminderSelection(
        string bluetoothAddress,
        TreasureTagReminderIconKind kind,
        byte[]? customImageBytes)
    {
        BluetoothAddress = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        Kind = kind;
        CustomImageBytes = kind == TreasureTagReminderIconKind.Custom ? customImageBytes : null;
    }

    public string BluetoothAddress { get; }

    public TreasureTagReminderIconKind Kind { get; }

    public byte[]? CustomImageBytes { get; }
}
