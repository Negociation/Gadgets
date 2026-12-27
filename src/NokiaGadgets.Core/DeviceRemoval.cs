using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceRemoval
{
    // Deleting first prevents monitoring from reopening the accessory while it disconnects.
    public static async Task<Exception?> RemoveAsync(
        DeviceCatalogService catalog,
        string bluetoothAddress,
        Func<string, Task> disconnectAsync)
    {
        if (catalog is null)
        {
            throw new ArgumentNullException(nameof(catalog));
        }

        if (disconnectAsync is null)
        {
            throw new ArgumentNullException(nameof(disconnectAsync));
        }

        await catalog.HideAsync(bluetoothAddress).ConfigureAwait(true);
        if (!ConnectedDevice.IsBluetoothAddress(bluetoothAddress))
        {
            return null;
        }

        try
        {
            await disconnectAsync(bluetoothAddress).ConfigureAwait(true);
            return null;
        }
        catch (Exception exception)
        {
            return exception;
        }
    }
}
