using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class ChargerBlinkWriterTests
{
    [Fact]
    public async Task Led_toggle_clears_double_blink_without_latching_it_on()
    {
        var gatt = new RecordingGattClient();
        var writer = new ChargerBlinkWriter(gatt);

        await writer.ApplyLedToggleAsync("5C:31:3E:3B:95:9D", enabled: true);
        await writer.ApplyLedToggleAsync("5C:31:3E:3B:95:9D", enabled: false);

        Assert.Equal(new byte[] { ChargerBlinkPulse.Clear, ChargerBlinkPulse.Clear }, gatt.Values);
        Assert.All(gatt.Writes, write =>
        {
            Assert.Equal(NokiaUuids.MyrskyService, write.ServiceUuid);
            Assert.Equal(NokiaUuids.MyrskyDoubleBlink, write.CharacteristicUuid);
            Assert.True(write.WriteWithoutResponse);
        });
    }

    [Fact]
    public async Task Notification_start_writes_double_blink_without_clearing_it()
    {
        var gatt = new RecordingGattClient();
        var writer = new ChargerBlinkWriter(gatt);

        await writer.StartNotificationAsync("5C:31:3E:3B:95:9D");

        Assert.Equal(new byte[] { ChargerBlinkPulse.Start }, gatt.Values);
    }

    [Fact]
    public async Task Notification_end_clears_double_blink()
    {
        var gatt = new RecordingGattClient();
        var writer = new ChargerBlinkWriter(gatt);

        await writer.StartNotificationAsync("5C:31:3E:3B:95:9D");
        await writer.ClearAsync("5C:31:3E:3B:95:9D");

        Assert.Equal(new byte[] { ChargerBlinkPulse.Start, ChargerBlinkPulse.Clear }, gatt.Values);
    }

    private sealed class RecordingGattClient : IGattAccessoryClient
    {
        public List<byte> Values { get; } = new();

        public List<RecordedWrite> Writes { get; } = new();

        public Task<byte?> ReadByteAsync(string bluetoothAddress, Guid serviceUuid, Guid characteristicUuid)
        {
            return Task.FromResult<byte?>(null);
        }

        public Task<byte[]?> ReadBytesAsync(string bluetoothAddress, Guid serviceUuid, Guid characteristicUuid)
        {
            return Task.FromResult<byte[]?>(null);
        }

        public Task<string?> ReadStringAsync(string bluetoothAddress, Guid serviceUuid, Guid characteristicUuid)
        {
            return Task.FromResult<string?>(null);
        }

        public Task WriteByteAsync(
            string bluetoothAddress,
            Guid serviceUuid,
            Guid characteristicUuid,
            byte value,
            bool writeWithoutResponse)
        {
            Values.Add(value);
            Writes.Add(new RecordedWrite(serviceUuid, characteristicUuid, value, writeWithoutResponse));
            return Task.CompletedTask;
        }

        public Task WriteBytesAsync(
            string bluetoothAddress,
            Guid serviceUuid,
            Guid characteristicUuid,
            byte[] payload,
            bool writeWithoutResponse)
        {
            return Task.CompletedTask;
        }

        public Task<byte[]?> ExchangeAsync(
            string bluetoothAddress,
            Guid serviceUuid,
            Guid writeCharacteristicUuid,
            Guid notifyCharacteristicUuid,
            byte[] payload,
            TimeSpan timeout)
        {
            return Task.FromResult<byte[]?>(null);
        }
    }

    private sealed record RecordedWrite(
        Guid ServiceUuid,
        Guid CharacteristicUuid,
        byte Value,
        bool WriteWithoutResponse);
}
