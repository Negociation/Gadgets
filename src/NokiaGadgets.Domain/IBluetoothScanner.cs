namespace NokiaGadgets.Domain;

public interface IBluetoothScanner
{
    Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync();
}

public interface IProgressiveBluetoothScanner : IBluetoothScanner
{
    Task<IReadOnlyList<ConnectedDevice>> ScanAsync(
        Func<IReadOnlyList<ConnectedDevice>, Task>? discovered);
}
