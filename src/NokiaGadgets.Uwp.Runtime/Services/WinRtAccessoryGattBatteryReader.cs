using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    // Temporary GATT access for battery reads; it does not keep a connection open.
    public sealed class WinRtAccessoryGattBatteryReader
    {
        private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(3);
        private static readonly TimeSpan JblTimeout = TimeSpan.FromSeconds(2);
        private const byte InfoCommand = 0x12;

        public Task<SharedGattBatterySnapshot> ReadStandardAsync(string address, bool allowDiscovery)
        {
            return WithTimeoutAsync(address, "gatt", ReadTimeout, () => ReadStandardCoreAsync(address, allowDiscovery));
        }

        public Task<SharedGattBatterySnapshot> ReadGenericAsync(string address)
        {
            return WithTimeoutAsync(address, "gatt", ReadTimeout, () => ReadStandardCoreAsync(address, true, true));
        }

        public Task<SharedGattBatterySnapshot> ReadJblAsync(string address, string name)
        {
            return WithTimeoutAsync(
                address,
                "jbl-battery",
                TimeSpan.FromSeconds(4),
                () => ReadJblCoreAsync(address, name));
        }

        private static async Task<SharedGattBatterySnapshot> ReadStandardCoreAsync(
            string address, bool allowDiscovery, bool usesGenericBattery = false)
        {
            using (var device = await BluetoothLEDevice.FromBluetoothAddressAsync(Parse(address)))
            {
                if (device == null)
                {
                    RuntimeDiagnosticLog.Write("gatt", "Bluetooth LE device unavailable addr=" + address);
                    return SharedGattBatterySnapshot.Empty;
                }

                using (var service = await OpenServiceAsync(device, NokiaUuids.Battery, allowDiscovery).ConfigureAwait(false))
                {
                    if (service == null)
                    {
                        RuntimeDiagnosticLog.Write("gatt", "standard battery service unavailable addr=" + address);
                        return SharedGattBatterySnapshot.Empty;
                    }

                    var characteristic = await FindCharacteristicAsync(service, NokiaUuids.BatteryLevel).ConfigureAwait(false);
                    if (characteristic == null)
                    {
                        return SharedGattBatterySnapshot.Empty;
                    }

                    var result = await characteristic.ReadValueAsync(BluetoothCacheMode.Uncached);
                    if (result.Status != GattCommunicationStatus.Success || result.Value == null || result.Value.Length == 0)
                    {
                        result = await characteristic.ReadValueAsync(BluetoothCacheMode.Cached);
                    }

                    if (result.Status != GattCommunicationStatus.Success || result.Value == null || result.Value.Length == 0)
                    {
                        return SharedGattBatterySnapshot.Empty;
                    }

                    if (!usesGenericBattery)
                    {
                        return new SharedGattBatterySnapshot(DataReader.FromBuffer(result.Value).ReadByte(), false);
                    }

                    var bytes = new byte[result.Value.Length];
                    DataReader.FromBuffer(result.Value).ReadBytes(bytes);
                    var percent = GenericGattBattery.Parse(bytes);
                    RuntimeDiagnosticLog.Write(
                        "gatt",
                        "addr=" + address + " standard battery="
                        + (percent.HasValue ? percent.Value.ToString() : GenericGattBattery.UnavailableText)
                        + " data=" + RuntimeDiagnosticLog.FormatBytes(bytes));
                    return new SharedGattBatterySnapshot(percent, false);
                }
            }
        }

        private static async Task<SharedGattBatterySnapshot> ReadJblCoreAsync(string address, string name)
        {
            using (var device = await BluetoothLEDevice.FromBluetoothAddressAsync(Parse(address)))
            {
                if (device == null)
                {
                    return SharedGattBatterySnapshot.Empty;
                }

                using (var service = await OpenServiceAsync(device, JblUuids.ControlService, true).ConfigureAwait(false))
                {
                    if (service == null)
                    {
                        return SharedGattBatterySnapshot.Empty;
                    }

                    var write = await FindCharacteristicAsync(service, JblUuids.Write).ConfigureAwait(false);
                    var notify = await FindCharacteristicAsync(service, JblUuids.Notify).ConfigureAwait(false);
                    if (write == null || notify == null)
                    {
                        return SharedGattBatterySnapshot.Empty;
                    }

                    var buffer = new List<byte>();
                    var completion = new TaskCompletionSource<bool>();
                    Windows.Foundation.TypedEventHandler<GattCharacteristic, GattValueChangedEventArgs> handler = (sender, args) =>
                    {
                        if (args.CharacteristicValue == null || args.CharacteristicValue.Length == 0)
                        {
                            return;
                        }

                        var chunk = new byte[args.CharacteristicValue.Length];
                        DataReader.FromBuffer(args.CharacteristicValue).ReadBytes(chunk);
                        lock (buffer)
                        {
                            buffer.AddRange(chunk);
                            foreach (var frame in JblAaFrame.Decode(buffer.ToArray()))
                            {
                                if (frame.Command == InfoCommand)
                                {
                                    completion.TrySetResult(true);
                                }
                            }
                        }
                    };

                    notify.ValueChanged += handler;
                    try
                    {
                        var status = await notify.WriteClientCharacteristicConfigurationDescriptorAsync(
                            GattClientCharacteristicConfigurationDescriptorValue.Notify);
                        if (status != GattCommunicationStatus.Success)
                        {
                            RuntimeDiagnosticLog.Write("jbl-battery", "subscribe addr=" + address + " status=" + status);
                            return SharedGattBatterySnapshot.Empty;
                        }

                        var writer = new DataWriter();
                        writer.WriteBytes(JblBattery.RequestFor(name));
                        var option = write.CharacteristicProperties.HasFlag(GattCharacteristicProperties.Write)
                            ? GattWriteOption.WriteWithResponse
                            : GattWriteOption.WriteWithoutResponse;
                        status = await write.WriteValueAsync(writer.DetachBuffer(), option);
                        if (status != GattCommunicationStatus.Success)
                        {
                            RuntimeDiagnosticLog.Write("jbl-battery", "write addr=" + address + " status=" + status);
                            return SharedGattBatterySnapshot.Empty;
                        }

                        await Task.WhenAny(completion.Task, Task.Delay(JblTimeout)).ConfigureAwait(false);
                        lock (buffer)
                        {
                            return JblBattery.Parse(name, buffer.ToArray());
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
                        catch (Exception exception)
                        {
                            RuntimeDiagnosticLog.Write("jbl-battery", exception);
                        }
                    }
                }
            }
        }

        private static async Task<GattDeviceService> OpenServiceAsync(BluetoothLEDevice device, Guid uuid, bool allowDiscovery)
        {
            var service = TakeFirst(await device.GetGattServicesForUuidAsync(uuid, BluetoothCacheMode.Cached));
            if (service != null || !allowDiscovery)
            {
                return service;
            }

            return TakeFirst(await device.GetGattServicesForUuidAsync(uuid, BluetoothCacheMode.Uncached));
        }

        private static GattDeviceService TakeFirst(GattDeviceServicesResult result)
        {
            if (result == null)
            {
                return null;
            }

            GattDeviceService first = null;
            foreach (var service in result.Services)
            {
                if (first == null && result.Status == GattCommunicationStatus.Success)
                {
                    first = service;
                }
                else
                {
                    service.Dispose();
                }
            }

            return first;
        }

        private static async Task<GattCharacteristic> FindCharacteristicAsync(GattDeviceService service, Guid uuid)
        {
            var result = await service.GetCharacteristicsForUuidAsync(uuid, BluetoothCacheMode.Cached);
            if (result.Status != GattCommunicationStatus.Success || result.Characteristics.Count == 0)
            {
                result = await service.GetCharacteristicsForUuidAsync(uuid, BluetoothCacheMode.Uncached);
            }

            return result.Status == GattCommunicationStatus.Success && result.Characteristics.Count > 0
                ? result.Characteristics[0]
                : null;
        }

        private static async Task<SharedGattBatterySnapshot> WithTimeoutAsync(
            string address,
            string source,
            TimeSpan timeout,
            Func<Task<SharedGattBatterySnapshot>> action)
        {
            try
            {
                var read = action();
                var finished = await Task.WhenAny(read, Task.Delay(timeout)).ConfigureAwait(false);
                if (finished != read)
                {
                    ObserveLateFailure(read, source);
                    RuntimeDiagnosticLog.Write(source, "timeout addr=" + address);
                    return SharedGattBatterySnapshot.Empty;
                }

                var result = await read.ConfigureAwait(false);
                RuntimeDiagnosticLog.Write(
                    source,
                    "addr=" + address + " battery=" + (result.Percent.HasValue ? result.Percent.Value.ToString() : "null"));
                return result;
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write(source, exception);
                return SharedGattBatterySnapshot.Empty;
            }
        }

        internal static void ObserveLateFailure(Task task, string source)
        {
            _ = task.ContinueWith(
                failed => RuntimeDiagnosticLog.Write(source, failed.Exception.GetBaseException()),
                TaskContinuationOptions.OnlyOnFaulted);
        }

        private static ulong Parse(string address)
        {
            return Convert.ToUInt64(ConnectedDevice.NormalizeAddress(address).Replace(":", string.Empty), 16);
        }
    }
}
