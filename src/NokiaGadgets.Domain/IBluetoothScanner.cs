namespace NokiaGadgets.Domain;

public interface IBluetoothScanner
{
    Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync();
}
