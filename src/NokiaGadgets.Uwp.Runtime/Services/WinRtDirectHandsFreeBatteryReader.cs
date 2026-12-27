using System;
using System.Text;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Rfcomm;
using Windows.Networking;
using Windows.Networking.Sockets;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    // Last-resort mobile fallback for headsets whose battery is only reported over Hands-Free.
    public sealed class WinRtDirectHandsFreeBatteryReader
    {
        private const string Source = "hands-free-direct";
        private const uint ChunkSize = 256;
        private static readonly TimeSpan ReadTimeout = TimeSpan.FromSeconds(6);

        public async Task<int?> ReadAsync(string bluetoothAddress)
        {
            var connection = new Connection { Socket = new StreamSocket() };
            BluetoothDevice device = null;
            RfcommDeviceServicesResult services = null;
            try
            {
                var address = Convert.ToUInt64(
                    ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty), 16);
                device = await BluetoothDevice.FromBluetoothAddressAsync(address);
                if (device == null)
                {
                    RuntimeDiagnosticLog.Write(Source, "device missing addr=" + bluetoothAddress);
                    return null;
                }

                var serviceId = RfcommServiceId.FromUuid(NokiaUuids.HandsFree);
                services = await device.GetRfcommServicesForIdAsync(serviceId, BluetoothCacheMode.Cached);
                RuntimeDiagnosticLog.Write(
                    Source,
                    "discovery addr=" + bluetoothAddress + " cached=" + services.Services.Count
                    + " error=" + services.Error);
                HostName host = device.HostName;
                var serviceName = serviceId.AsString();
                if (services.Services.Count > 0)
                {
                    host = services.Services[0].ConnectionHostName;
                    serviceName = services.Services[0].ConnectionServiceName;
                }

                var session = new HandsFreeBatterySession();
                var exchange = ExchangeAsync(connection, host, serviceName, session, bluetoothAddress);
                var finished = await Task.WhenAny(exchange, Task.Delay(ReadTimeout)).ConfigureAwait(false);
                if (finished == exchange)
                {
                    await exchange.ConfigureAwait(false);
                }
                else
                {
                    WinRtAccessoryGattBatteryReader.ObserveLateFailure(exchange, Source);
                    RuntimeDiagnosticLog.Write(Source, "timeout addr=" + bluetoothAddress);
                }

                RuntimeDiagnosticLog.Write(
                    Source,
                    "addr=" + bluetoothAddress + " battery="
                    + (session.BatteryPercent.HasValue ? session.BatteryPercent.Value.ToString() : "null"));
                return session.BatteryPercent;
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write(
                    Source,
                    "addr=" + bluetoothAddress + " " + exception.GetType().Name
                    + " hr=0x" + exception.HResult.ToString("X8")
                    + " socket=" + SocketError.GetStatus(exception.HResult)
                    + " " + exception.Message);
                return null;
            }
            finally
            {
                connection.Close();
                if (services != null)
                {
                    foreach (var service in services.Services)
                    {
                        service.Dispose();
                    }
                }

                device?.Dispose();
            }
        }

        private static async Task ExchangeAsync(
            Connection connection,
            HostName host,
            string serviceName,
            HandsFreeBatterySession session,
            string address)
        {
            var socket = connection.Socket;
            try
            {
                await socket.ConnectAsync(host, serviceName);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write(
                    Source,
                    "default connection failed addr=" + address
                    + " hr=0x" + exception.HResult.ToString("X8")
                    + " socket=" + SocketError.GetStatus(exception.HResult)
                    + "; retrying with Bluetooth encryption");
                socket = connection.Replace();
                if (socket == null)
                {
                    return;
                }

                await socket.ConnectAsync(
                    host,
                    serviceName,
                    SocketProtectionLevel.BluetoothEncryptionAllowNullAuthentication);
            }

            RuntimeDiagnosticLog.Write(Source, "connected addr=" + address);
            var reader = new DataReader(socket.InputStream) { InputStreamOptions = InputStreamOptions.Partial };
            var writer = new DataWriter(socket.OutputStream);
            try
            {
                while (!session.BatteryPercent.HasValue && !session.ShouldStop)
                {
                    var loaded = await reader.LoadAsync(ChunkSize);
                    if (loaded == 0)
                    {
                        break;
                    }

                    var data = new byte[loaded];
                    reader.ReadBytes(data);
                    LogCommands(address, data);
                    foreach (var response in session.Receive(data))
                    {
                        writer.WriteBytes(Encoding.ASCII.GetBytes(response));
                        await writer.StoreAsync();
                    }
                }
            }
            finally
            {
                reader.DetachStream();
                writer.DetachStream();
                reader.Dispose();
                writer.Dispose();
            }
        }

        private static void LogCommands(string address, byte[] data)
        {
            foreach (var line in Encoding.ASCII.GetString(data).Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var command = line.Trim();
                var separator = command.IndexOfAny(new[] { '=', '?' });
                var name = separator < 0 ? command : command.Substring(0, separator);
                if (!name.StartsWith("AT+", StringComparison.OrdinalIgnoreCase))
                {
                    name = name.StartsWith("ATD", StringComparison.OrdinalIgnoreCase) ? "ATD" : "other";
                }

                var isBattery = name.Equals("AT+IPHONEACCEV", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("AT+BIEV", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("AT+XAPL", StringComparison.OrdinalIgnoreCase)
                    || name.Equals("AT+BRSF", StringComparison.OrdinalIgnoreCase);
                RuntimeDiagnosticLog.Write(
                    Source,
                    "rx addr=" + address + " " + (isBattery ? command : name));
            }
        }

        private sealed class Connection
        {
            private readonly object _gate = new object();
            private bool _closed;

            public StreamSocket Socket { get; set; }

            public StreamSocket Replace()
            {
                lock (_gate)
                {
                    if (_closed)
                    {
                        return null;
                    }

                    Socket.Dispose();
                    Socket = new StreamSocket();
                    return Socket;
                }
            }

            public void Close()
            {
                lock (_gate)
                {
                    _closed = true;
                    Socket.Dispose();
                }
            }
        }
    }
}
