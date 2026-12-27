using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Rfcomm;
using Windows.Networking.Sockets;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtClassicBatteryReader
    {
        private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(8);

        public Task<int?> ReadPercentAsync(string bluetoothAddress)
        {
            return ReadPercentAsync(bluetoothAddress, null);
        }

        public async Task<int?> ReadPercentAsync(string bluetoothAddress, string deviceName)
        {
            RuntimeDiagnosticLog.Write(
                "rfcomm",
                "read start addr=" + bluetoothAddress + " name=" + (deviceName ?? string.Empty));
            var read = ReadCoreAsync(bluetoothAddress, deviceName);
            var finished = await Task.WhenAny(read, Task.Delay(ReadTimeout)).ConfigureAwait(true);
            if (finished != read)
            {
                RuntimeDiagnosticLog.Write(
                    "rfcomm",
                    "timeout addr=" + bluetoothAddress + " ms=" + (int)ReadTimeout.TotalMilliseconds);
                return null;
            }

            try
            {
                return await read.ConfigureAwait(true);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("rfcomm", exception);
                return null;
            }
        }

        private static async Task<int?> ReadCoreAsync(string bluetoothAddress, string deviceName)
        {
            BluetoothDevice device = null;
            var advertised = new List<RfcommDeviceService>();
            try
            {
                var address = Convert.ToUInt64(ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty), 16);
                device = await BluetoothDevice.FromBluetoothAddressAsync(address);
                if (device == null)
                {
                    RuntimeDiagnosticLog.Write("rfcomm", "device missing addr=" + bluetoothAddress);
                    return null;
                }

                advertised.AddRange(await EnumerateServicesAsync(device).ConfigureAwait(true));
                foreach (var serviceId in ClassicBatteryRfcomm.ServiceIdsFor(deviceName))
                {
                    var service = FindAdvertised(advertised, serviceId)
                        ?? await FindServiceAsync(device, serviceId).ConfigureAwait(true);
                    if (service == null)
                    {
                        RuntimeDiagnosticLog.Write("rfcomm", "sdp miss addr=" + bluetoothAddress + " uuid=" + serviceId);
                        continue;
                    }

                    if (!advertised.Contains(service))
                    {
                        advertised.Add(service);
                    }

                    RuntimeDiagnosticLog.Write(
                        "rfcomm",
                        "sdp hit addr=" + bluetoothAddress + " uuid=" + service.ServiceId.Uuid + " host=" + service.ConnectionHostName);

                    var percent = await ReadFromServiceAsync(bluetoothAddress, service).ConfigureAwait(true);
                    if (percent != null)
                    {
                        RuntimeDiagnosticLog.Write(
                            "rfcomm",
                            "ok addr=" + bluetoothAddress + " uuid=" + service.ServiceId.Uuid + " battery=" + percent.Value);
                        return percent;
                    }
                }

                RuntimeDiagnosticLog.Write("rfcomm", "no battery addr=" + bluetoothAddress);
                return null;
            }
            finally
            {
                foreach (var service in advertised)
                {
                    service.Dispose();
                }

                if (device != null)
                {
                    device.Dispose();
                }
            }
        }

        private static async Task<int?> ReadFromServiceAsync(string bluetoothAddress, RfcommDeviceService service)
        {
            StreamSocket socket = null;
            try
            {
                socket = await ConnectAsync(service).ConfigureAwait(true);
                RuntimeDiagnosticLog.Write("rfcomm", "connected addr=" + bluetoothAddress + " uuid=" + service.ServiceId.Uuid);

                var btaapRequest = BtaapBattery.CreateReadRequest();
                RuntimeDiagnosticLog.Write("rfcomm", "btaap tx " + RuntimeDiagnosticLog.FormatBytes(btaapRequest));
                var btaap = await ExchangeAsync(socket, btaapRequest).ConfigureAwait(true);
                RuntimeDiagnosticLog.Write("rfcomm", "btaap rx " + RuntimeDiagnosticLog.FormatBytes(btaap));
                var percent = BtaapBattery.TryReadPercent(btaap);
                if (percent != null)
                {
                    return percent;
                }

                var gaiaRequest = GaiaBattery.CreateReadRequest();
                RuntimeDiagnosticLog.Write("rfcomm", "gaia tx " + RuntimeDiagnosticLog.FormatBytes(gaiaRequest));
                var gaia = await ExchangeAsync(socket, gaiaRequest).ConfigureAwait(true);
                RuntimeDiagnosticLog.Write("rfcomm", "gaia rx " + RuntimeDiagnosticLog.FormatBytes(gaia));
                return GaiaBattery.TryReadPercent(gaia);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write(
                    "rfcomm",
                    "core fail addr=" + bluetoothAddress + " uuid=" + service.ServiceId.Uuid + " " + exception.GetType().Name + " " + exception.Message);
                return null;
            }
            finally
            {
                if (socket != null)
                {
                    socket.Dispose();
                }
            }
        }

        private static async Task<StreamSocket> ConnectAsync(RfcommDeviceService service)
        {
            var socket = new StreamSocket();
            try
            {
                await socket.ConnectAsync(
                    service.ConnectionHostName,
                    service.ConnectionServiceName,
                    SocketProtectionLevel.BluetoothEncryptionAllowNullAuthentication);
                return socket;
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("rfcomm", "connect encrypted fail " + exception.Message);
                socket.Dispose();
            }

            socket = new StreamSocket();
            await socket.ConnectAsync(service.ConnectionHostName, service.ConnectionServiceName);
            return socket;
        }

        private static async Task<IReadOnlyList<RfcommDeviceService>> EnumerateServicesAsync(BluetoothDevice device)
        {
            var cached = await device.GetRfcommServicesAsync(BluetoothCacheMode.Cached);
            LogAdvertised("Cached", cached);
            if (cached.Services.Count > 0)
            {
                return CopyServices(cached);
            }

            DisposeResult(cached);
            var uncached = await device.GetRfcommServicesAsync(BluetoothCacheMode.Uncached);
            LogAdvertised("Uncached", uncached);
            return CopyServices(uncached);
        }

        private static RfcommDeviceService FindAdvertised(IReadOnlyList<RfcommDeviceService> advertised, Guid serviceId)
        {
            foreach (var service in advertised)
            {
                if (ClassicBatteryRfcomm.MatchesAdvertisedService(serviceId, service.ServiceId.Uuid))
                {
                    return service;
                }
            }

            return null;
        }

        private static async Task<RfcommDeviceService> FindServiceAsync(BluetoothDevice device, Guid serviceUuid)
        {
            var cached = await FindServiceAsync(device, serviceUuid, BluetoothCacheMode.Cached).ConfigureAwait(true);
            if (cached != null)
            {
                return cached;
            }

            return await FindServiceAsync(device, serviceUuid, BluetoothCacheMode.Uncached).ConfigureAwait(true);
        }

        private static async Task<RfcommDeviceService> FindServiceAsync(
            BluetoothDevice device,
            Guid serviceUuid,
            BluetoothCacheMode cacheMode)
        {
            var services = await device.GetRfcommServicesForIdAsync(RfcommServiceId.FromUuid(serviceUuid), cacheMode);
            RuntimeDiagnosticLog.Write(
                "rfcomm",
                "sdp " + cacheMode + " uuid=" + serviceUuid + " count=" + services.Services.Count + " error=" + services.Error);
            if (services.Services.Count == 0)
            {
                DisposeResult(services);
                return null;
            }

            for (var index = 1; index < services.Services.Count; index++)
            {
                services.Services[index].Dispose();
            }

            return services.Services[0];
        }

        private static void LogAdvertised(string cacheMode, RfcommDeviceServicesResult result)
        {
            RuntimeDiagnosticLog.Write(
                "rfcomm",
                "sdp " + cacheMode + " all count=" + result.Services.Count + " error=" + result.Error);
            foreach (var service in result.Services)
            {
                RuntimeDiagnosticLog.Write("rfcomm", "advertised uuid=" + service.ServiceId.Uuid);
            }
        }

        private static IReadOnlyList<RfcommDeviceService> CopyServices(RfcommDeviceServicesResult result)
        {
            var copy = new List<RfcommDeviceService>(result.Services.Count);
            foreach (var service in result.Services)
            {
                copy.Add(service);
            }

            return copy;
        }

        private static async Task<byte[]> ExchangeAsync(StreamSocket socket, byte[] request)
        {
            var writer = new DataWriter(socket.OutputStream);
            writer.WriteBytes(request);
            await writer.StoreAsync();

            var reader = new DataReader(socket.InputStream) { InputStreamOptions = InputStreamOptions.Partial };
            var loaded = await reader.LoadAsync(64);
            if (loaded == 0)
            {
                return Array.Empty<byte>();
            }

            var buffer = new byte[loaded];
            reader.ReadBytes(buffer);
            return buffer;
        }

        private static void DisposeResult(RfcommDeviceServicesResult services)
        {
            if (services == null)
            {
                return;
            }

            foreach (var item in services.Services)
            {
                item.Dispose();
            }
        }
    }
}
