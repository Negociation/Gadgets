using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtGattAccessoryClient : IGattAccessoryClient
    {
        private const int ConnectionAttempts = 3;
        private static readonly TimeSpan RetryDelay = TimeSpan.FromMilliseconds(400);
        private static readonly object SessionGate = new object();
        private static readonly Dictionary<string, GattSession> Sessions =
            new Dictionary<string, GattSession>(StringComparer.OrdinalIgnoreCase);

        public static void Release(string bluetoothAddress)
        {
            var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            GattSession session;
            lock (SessionGate)
            {
                if (!Sessions.TryGetValue(normalized, out session))
                {
                    return;
                }

                Sessions.Remove(normalized);
            }

            session.MaintainConnection = false;
            session.Dispose();
        }

        public async Task<byte?> ReadByteAsync(string bluetoothAddress, Guid serviceUuid, Guid characteristicUuid)
        {
            if (await IsMockDeviceAsync(bluetoothAddress).ConfigureAwait(true))
            {
                var mocks = await WinRtBluetoothScanner.ReadMockDevicesAsync().ConfigureAwait(true);
                return BluetoothMockGattCatalog.ReadByte(mocks, bluetoothAddress, serviceUuid, characteristicUuid);
            }

            byte? value = null;
            await WithCharacteristicAsync(bluetoothAddress, serviceUuid, characteristicUuid, async characteristic =>
            {
                var result = await characteristic.ReadValueAsync(BluetoothCacheMode.Uncached);
                if (result.Status != GattCommunicationStatus.Success || result.Value == null || result.Value.Length == 0)
                {
                    return;
                }

                var reader = DataReader.FromBuffer(result.Value);
                value = reader.ReadByte();
            }).ConfigureAwait(true);
            return value;
        }

        public async Task<byte[]?> ReadBytesAsync(string bluetoothAddress, Guid serviceUuid, Guid characteristicUuid)
        {
            if (await IsMockDeviceAsync(bluetoothAddress).ConfigureAwait(true))
            {
                var mocks = await WinRtBluetoothScanner.ReadMockDevicesAsync().ConfigureAwait(true);
                return BluetoothMockGattCatalog.ReadBytes(mocks, bluetoothAddress, serviceUuid, characteristicUuid);
            }

            byte[]? value = null;
            var read = WithCharacteristicAsync(bluetoothAddress, serviceUuid, characteristicUuid, async characteristic =>
            {
                var result = await characteristic.ReadValueAsync(BluetoothCacheMode.Uncached);
                if (result.Status != GattCommunicationStatus.Success || result.Value == null || result.Value.Length == 0)
                {
                    return;
                }

                var reader = DataReader.FromBuffer(result.Value);
                value = new byte[result.Value.Length];
                reader.ReadBytes(value);
            });
            var finished = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(2))).ConfigureAwait(true);
            if (finished != read)
            {
                return null;
            }

            await read.ConfigureAwait(true);
            return value;
        }

        public async Task<string?> ReadStringAsync(string bluetoothAddress, Guid serviceUuid, Guid characteristicUuid)
        {
            if (await IsMockDeviceAsync(bluetoothAddress).ConfigureAwait(true))
            {
                var mocks = await WinRtBluetoothScanner.ReadMockDevicesAsync().ConfigureAwait(true);
                return BluetoothMockGattCatalog.ReadString(mocks, bluetoothAddress, characteristicUuid);
            }

            string? value = null;
            await WithCharacteristicAsync(bluetoothAddress, serviceUuid, characteristicUuid, async characteristic =>
            {
                var payload = await ReadStringPayloadAsync(characteristic).ConfigureAwait(true);
                value = GattStringDecoder.Decode(payload);
            }).ConfigureAwait(true);
            return value;
        }

        public async Task WriteByteAsync(
            string bluetoothAddress,
            Guid serviceUuid,
            Guid characteristicUuid,
            byte value,
            bool writeWithoutResponse)
        {
            if (GattCommandGuard.IsForbidden(characteristicUuid))
            {
                throw new InvalidOperationException("Este comando GATT está bloqueado neste aplicativo.");
            }

            if (await IsMockDeviceAsync(bluetoothAddress).ConfigureAwait(true))
            {
                return;
            }

            var written = false;
            await WithCharacteristicAsync(bluetoothAddress, serviceUuid, characteristicUuid, async characteristic =>
            {
                var writer = new DataWriter();
                writer.WriteByte(value);
                var properties = characteristic.CharacteristicProperties;
                var withoutResponse = GattWriteMode.ShouldWriteWithoutResponse(
                    writeWithoutResponse,
                    properties.HasFlag(GattCharacteristicProperties.Write),
                    properties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse));
                var option = withoutResponse ? GattWriteOption.WriteWithoutResponse : GattWriteOption.WriteWithResponse;
                var status = await characteristic.WriteValueAsync(writer.DetachBuffer(), option);
                if (status != GattCommunicationStatus.Success)
                {
                    throw new InvalidOperationException("Falha ao gravar GATT: " + status);
                }

                written = true;
            }).ConfigureAwait(true);

            if (!written)
            {
                throw new InvalidOperationException("Característica GATT não encontrada no aparelho.");
            }
        }

        public async Task WriteBytesAsync(
            string bluetoothAddress,
            Guid serviceUuid,
            Guid characteristicUuid,
            byte[] payload,
            bool writeWithoutResponse)
        {
            if (GattCommandGuard.IsForbidden(characteristicUuid))
            {
                throw new InvalidOperationException("Este comando GATT está bloqueado neste aplicativo.");
            }

            if (await IsMockDeviceAsync(bluetoothAddress).ConfigureAwait(true))
            {
                return;
            }

            var written = false;
            await WithCharacteristicAsync(bluetoothAddress, serviceUuid, characteristicUuid, async characteristic =>
            {
                await WritePayloadAsync(characteristic, payload, writeWithoutResponse).ConfigureAwait(true);
                written = true;
            }).ConfigureAwait(true);

            if (!written)
            {
                throw new InvalidOperationException("Característica GATT não encontrada no aparelho.");
            }
        }

        public async Task<byte[]?> ExchangeAsync(
            string bluetoothAddress,
            Guid serviceUuid,
            Guid writeCharacteristicUuid,
            Guid notifyCharacteristicUuid,
            byte[] payload,
            TimeSpan timeout)
        {
            if (await IsMockDeviceAsync(bluetoothAddress).ConfigureAwait(true))
            {
                return Array.Empty<byte>();
            }

            byte[]? collected = null;
            await WithServiceAsync(bluetoothAddress, serviceUuid, async service =>
            {
                var writes = await GetCharacteristicsAsync(service, writeCharacteristicUuid).ConfigureAwait(true);
                var notifies = await GetCharacteristicsAsync(service, notifyCharacteristicUuid).ConfigureAwait(true);
                if (writes == null || writes.Status != GattCommunicationStatus.Success || writes.Characteristics.Count == 0
                    || notifies == null || notifies.Status != GattCommunicationStatus.Success || notifies.Characteristics.Count == 0)
                {
                    return;
                }

                var write = writes.Characteristics[0];
                var notify = notifies.Characteristics[0];
                var buffer = new List<byte>();
                var gate = new TaskCompletionSource<bool>();
                Windows.Foundation.TypedEventHandler<GattCharacteristic, GattValueChangedEventArgs> handler = (sender, args) =>
                {
                    if (args.CharacteristicValue == null || args.CharacteristicValue.Length == 0)
                    {
                        return;
                    }

                    var reader = DataReader.FromBuffer(args.CharacteristicValue);
                    var chunk = new byte[args.CharacteristicValue.Length];
                    reader.ReadBytes(chunk);
                    lock (buffer)
                    {
                        buffer.AddRange(chunk);
                    }

                    gate.TrySetResult(true);
                };

                notify.ValueChanged += handler;
                try
                {
                    await notify.WriteClientCharacteristicConfigurationDescriptorAsync(
                        GattClientCharacteristicConfigurationDescriptorValue.Notify);
                    await WritePayloadAsync(write, payload, writeWithoutResponse: false).ConfigureAwait(true);
                    var completed = await Task.WhenAny(gate.Task, Task.Delay(timeout)).ConfigureAwait(true);
                    if (completed == gate.Task)
                    {
                        await Task.Delay(350).ConfigureAwait(true);
                    }

                    lock (buffer)
                    {
                        collected = buffer.ToArray();
                    }
                }
                finally
                {
                    notify.ValueChanged -= handler;
                    try
                    {
                        await notify.WriteClientCharacteristicConfigurationDescriptorAsync(
                            GattClientCharacteristicConfigurationDescriptorValue.None);
                    }
                    catch (Exception)
                    {
                    }
                }
            }).ConfigureAwait(true);

            return collected;
        }

        private static async Task WritePayloadAsync(GattCharacteristic characteristic, byte[] payload, bool writeWithoutResponse)
        {
            var writer = new DataWriter();
            writer.WriteBytes(payload ?? Array.Empty<byte>());
            var properties = characteristic.CharacteristicProperties;
            var withoutResponse = GattWriteMode.ShouldWriteWithoutResponse(
                writeWithoutResponse,
                properties.HasFlag(GattCharacteristicProperties.Write),
                properties.HasFlag(GattCharacteristicProperties.WriteWithoutResponse));
            var option = withoutResponse ? GattWriteOption.WriteWithoutResponse : GattWriteOption.WriteWithResponse;
            var status = await characteristic.WriteValueAsync(writer.DetachBuffer(), option);
            if (status != GattCommunicationStatus.Success)
            {
                throw new InvalidOperationException("Falha ao gravar GATT: " + status);
            }
        }

        private static async Task<byte[]?> ReadStringPayloadAsync(GattCharacteristic characteristic)
        {
            var cached = await ReadPayloadAsync(characteristic, BluetoothCacheMode.Cached).ConfigureAwait(true);
            if (cached != null)
            {
                return cached;
            }

            return await ReadPayloadAsync(characteristic, BluetoothCacheMode.Uncached).ConfigureAwait(true);
        }

        private static async Task<byte[]?> ReadPayloadAsync(GattCharacteristic characteristic, BluetoothCacheMode cacheMode)
        {
            try
            {
                var result = await characteristic.ReadValueAsync(cacheMode);
                if (result.Status != GattCommunicationStatus.Success || result.Value == null || result.Value.Length == 0)
                {
                    return null;
                }

                var reader = DataReader.FromBuffer(result.Value);
                var payload = new byte[result.Value.Length];
                reader.ReadBytes(payload);
                return payload;
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static async Task WithServiceAsync(
            string bluetoothAddress,
            Guid serviceUuid,
            Func<GattDeviceService, Task> action)
        {
            Exception lastError = null;
            for (var attempt = 1; attempt <= ConnectionAttempts; attempt++)
            {
                BluetoothLEDevice device = null;
                try
                {
                    var address = ParseAddress(bluetoothAddress);
                    device = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
                    if (device != null)
                    {
                        CheckDisconnect(bluetoothAddress);
                        var supportsDeviceId = WinRtGattSessions.SupportsBluetoothDeviceId;
                        if (supportsDeviceId)
                        {
                            await HoldConnectionAsync(bluetoothAddress, device, null).ConfigureAwait(true);
                        }

                        var services = await GetServicesAsync(device, serviceUuid).ConfigureAwait(true);
                        if (services != null && services.Status == GattCommunicationStatus.Success && services.Services.Count > 0)
                        {
                            try
                            {
                                if (!supportsDeviceId)
                                {
                                    await HoldConnectionAsync(bluetoothAddress, device, services.Services[0]).ConfigureAwait(true);
                                }

                                await action(services.Services[0]).ConfigureAwait(true);
                                return;
                            }
                            finally
                            {
                                DisposeServices(services);
                            }
                        }
                    }
                }
                catch (Exception exception)
                {
                    lastError = exception;
                }
                finally
                {
                    device?.Dispose();
                }

                if (attempt < ConnectionAttempts)
                {
                    await Task.Delay(RetryDelay).ConfigureAwait(true);
                }
            }

            if (lastError != null)
            {
                throw lastError;
            }
        }

        private static async Task WithCharacteristicAsync(
            string bluetoothAddress,
            Guid serviceUuid,
            Guid characteristicUuid,
            Func<GattCharacteristic, Task> action)
        {
            Exception lastError = null;
            for (var attempt = 1; attempt <= ConnectionAttempts; attempt++)
            {
                try
                {
                    if (await TryUseCharacteristicAsync(bluetoothAddress, serviceUuid, characteristicUuid, action).ConfigureAwait(true))
                    {
                        return;
                    }
                }
                catch (Exception exception)
                {
                    lastError = exception;
                }

                if (attempt < ConnectionAttempts)
                {
                    await Task.Delay(RetryDelay).ConfigureAwait(true);
                }
            }

            if (lastError != null)
            {
                throw lastError;
            }
        }

        private static async Task<bool> TryUseCharacteristicAsync(
            string bluetoothAddress,
            Guid serviceUuid,
            Guid characteristicUuid,
            Func<GattCharacteristic, Task> action)
        {
            var address = ParseAddress(bluetoothAddress);
            var device = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
            if (device == null)
            {
                return false;
            }

            try
            {
                CheckDisconnect(bluetoothAddress);
                var supportsDeviceId = WinRtGattSessions.SupportsBluetoothDeviceId;
                if (supportsDeviceId)
                {
                    await HoldConnectionAsync(bluetoothAddress, device, null).ConfigureAwait(true);
                }

                var services = await GetServicesAsync(device, serviceUuid).ConfigureAwait(true);
                if (services == null || services.Status != GattCommunicationStatus.Success || services.Services.Count == 0)
                {
                    return false;
                }

                if (!supportsDeviceId)
                {
                    await HoldConnectionAsync(bluetoothAddress, device, services.Services[0]).ConfigureAwait(true);
                }

                var characteristics = await GetCharacteristicsAsync(services.Services[0], characteristicUuid).ConfigureAwait(true);
                if (characteristics == null || characteristics.Status != GattCommunicationStatus.Success || characteristics.Characteristics.Count == 0)
                {
                    return false;
                }

                await action(characteristics.Characteristics[0]).ConfigureAwait(true);
                return true;
            }
            finally
            {
                device.Dispose();
            }
        }

        private static async Task<GattDeviceServicesResult> GetServicesAsync(BluetoothLEDevice device, Guid serviceUuid)
        {
            var cached = await device.GetGattServicesForUuidAsync(serviceUuid, BluetoothCacheMode.Cached);
            if (cached.Status == GattCommunicationStatus.Success && cached.Services.Count > 0)
            {
                return cached;
            }

            DisposeServices(cached);
            return await device.GetGattServicesForUuidAsync(serviceUuid, BluetoothCacheMode.Uncached);
        }

        private static async Task<GattCharacteristicsResult> GetCharacteristicsAsync(GattDeviceService service, Guid characteristicUuid)
        {
            var cached = await service.GetCharacteristicsForUuidAsync(characteristicUuid, BluetoothCacheMode.Cached);
            if (cached.Status == GattCommunicationStatus.Success && cached.Characteristics.Count > 0)
            {
                return cached;
            }

            return await service.GetCharacteristicsForUuidAsync(characteristicUuid, BluetoothCacheMode.Uncached);
        }

        private static void DisposeServices(GattDeviceServicesResult services)
        {
            if (services == null)
            {
                return;
            }

            foreach (var service in services.Services)
            {
                service.Dispose();
            }
        }

        private static bool IsDisconnecting(string normalized)
        {
            var folder = Windows.Storage.ApplicationData.Current.LocalFolder.Path;
            return BluetoothDisconnectHoldStore.Contains(folder, normalized);
        }

        private static void CheckDisconnect(string bluetoothAddress)
        {
            var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            if (IsDisconnecting(normalized))
            {
                throw new InvalidOperationException("O acessório foi desconectado: " + normalized);
            }
        }

        private static async Task HoldConnectionAsync(
            string bluetoothAddress,
            BluetoothLEDevice device,
            GattDeviceService service)
        {
            var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            CheckDisconnect(bluetoothAddress);

            GattSession session;
            lock (SessionGate)
            {
                Sessions.TryGetValue(normalized, out session);
            }

            if (session == null)
            {
                session = await WinRtGattSessions.OpenAsync(device, service).ConfigureAwait(true);
                if (session == null)
                {
                    CheckDisconnect(bluetoothAddress);
                    return;
                }

                lock (SessionGate)
                {
                    if (IsDisconnecting(normalized))
                    {
                        session.Dispose();
                        throw new InvalidOperationException("O acessório foi desconectado: " + normalized);
                    }

                    Sessions[normalized] = session;
                }
            }

            try
            {
                session.MaintainConnection = true;
            }
            catch (Exception exception) when (GattSessionCompatibility.IsMissingInterface(exception))
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeDiagnosticLog.Write("gatt", exception);
            }
        }

        private static async Task<bool> IsMockDeviceAsync(string bluetoothAddress)
        {
            var mocks = await WinRtBluetoothScanner.ReadMockDevicesAsync().ConfigureAwait(true);
            return BluetoothMockDeviceCatalog.Contains(mocks, bluetoothAddress);
        }

        private static ulong ParseAddress(string bluetoothAddress)
        {
            var hex = ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty);
            return Convert.ToUInt64(hex, 16);
        }
    }
}
