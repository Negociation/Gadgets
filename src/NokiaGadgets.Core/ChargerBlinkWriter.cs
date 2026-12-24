using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class ChargerBlinkWriter
{
    private readonly IGattAccessoryClient _gatt;

    public ChargerBlinkWriter(IGattAccessoryClient gatt, Func<TimeSpan, Task>? delay = null)
    {
        _gatt = gatt ?? throw new ArgumentNullException(nameof(gatt));
        _ = delay;
    }

    public Task ApplyLedToggleAsync(string bluetoothAddress, bool enabled)
    {
        return WriteSequenceAsync(bluetoothAddress, ChargerBlinkPulse.ForLedToggle(enabled));
    }

    public Task StartNotificationAsync(string bluetoothAddress)
    {
        return WriteSequenceAsync(bluetoothAddress, ChargerBlinkPulse.ForNotification());
    }

    public Task ClearAsync(string bluetoothAddress)
    {
        return WriteAsync(bluetoothAddress, ChargerBlinkPulse.Clear);
    }

    private async Task WriteSequenceAsync(string bluetoothAddress, IReadOnlyList<byte> sequence)
    {
        foreach (var value in sequence)
        {
            await WriteAsync(bluetoothAddress, value).ConfigureAwait(false);
        }
    }

    private Task WriteAsync(string bluetoothAddress, byte value)
    {
        return _gatt.WriteByteAsync(
            bluetoothAddress,
            NokiaUuids.MyrskyService,
            NokiaUuids.MyrskyDoubleBlink,
            value,
            true);
    }
}
