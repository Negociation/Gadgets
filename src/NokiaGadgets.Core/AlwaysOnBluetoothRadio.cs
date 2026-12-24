namespace NokiaGadgets.Core;

internal sealed class AlwaysOnBluetoothRadio : IBluetoothRadioState
{
    public static AlwaysOnBluetoothRadio Instance { get; } = new();

    public bool IsOn => true;
}
