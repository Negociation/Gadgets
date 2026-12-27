using System.Runtime.InteropServices;

namespace NokiaGadgets.Core;

public static class BluetoothApiCompatibility
{
    private const int NoInterface = unchecked((int)0x80004002);

    // BluetoothLEDevice.BluetoothDeviceId requires UniversalApiContract 5 (Windows 10 1709).
    // GattDeviceService.Session is available from UniversalApiContract 4 (Windows 10 1703).
    public const ushort BluetoothDeviceIdContractVersion = 5;

    public static bool IsMissingInterface(Exception exception)
    {
        return exception is InvalidCastException
            || (exception is COMException && exception.HResult == NoInterface);
    }
}

public static class GattSessionCompatibility
{
    public const ushort BluetoothDeviceIdContractVersion = BluetoothApiCompatibility.BluetoothDeviceIdContractVersion;

    public static bool IsMissingInterface(Exception exception)
    {
        return BluetoothApiCompatibility.IsMissingInterface(exception);
    }

    public static async Task<TSession?> OpenAsync<TSession>(
        bool supportsBluetoothDeviceId,
        Func<Task<TSession?>> openFromDevice,
        Func<TSession?> openFromService,
        Action<Exception> onOptionalFailure)
        where TSession : class
    {
        return await OpenWithAsyncFallbackAsync(
            supportsBluetoothDeviceId,
            openFromDevice,
            () => Task.FromResult(openFromService()),
            onOptionalFailure).ConfigureAwait(true);
    }

    public static async Task<TSession?> OpenWithAsyncFallbackAsync<TSession>(
        bool supportsBluetoothDeviceId,
        Func<Task<TSession?>> openFromDevice,
        Func<Task<TSession?>> openFromService,
        Action<Exception> onOptionalFailure)
        where TSession : class
    {
        if (supportsBluetoothDeviceId)
        {
            try
            {
                return await openFromDevice().ConfigureAwait(true);
            }
            catch (Exception exception) when (IsMissingInterface(exception))
            {
                onOptionalFailure(exception);
            }
        }

        try
        {
            return await openFromService().ConfigureAwait(true);
        }
        catch (Exception exception) when (IsMissingInterface(exception))
        {
            // Maintaining the connection is optional; the discovered service can still perform the operation.
            onOptionalFailure(exception);
            return null;
        }
    }
}
