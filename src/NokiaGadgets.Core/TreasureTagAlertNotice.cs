namespace NokiaGadgets.Core;

public enum TreasureTagAlertKind
{
    KeyPress,
    Motion
}

public sealed class TreasureTagAlertNotice
{
    public TreasureTagAlertNotice(string bluetoothAddress, string name, TreasureTagAlertKind kind, byte value)
    {
        BluetoothAddress = bluetoothAddress ?? throw new ArgumentNullException(nameof(bluetoothAddress));
        Name = name ?? string.Empty;
        Kind = kind;
        Value = value;
    }

    public string BluetoothAddress { get; }

    public string Name { get; }

    public TreasureTagAlertKind Kind { get; }

    public byte Value { get; }
}
