using System;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Rfcomm;
using Windows.Networking.Sockets;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtClassicBatteryReader
    {
        public async Task<int?> ReadPercentAsync(string bluetoothAddress)
        {
            BluetoothDevice device = null;
            RfcommDeviceService service = null;
            StreamSocket socket = null;
            try
            {
                var address = Convert.ToUInt64(ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty), 16);
                device = await BluetoothDevice.FromBluetoothAddressAsync(address);
                if (device == null)
                {
                    return null;
                }

                var services = await device.GetRfcommServicesForIdAsync(RfcommServiceId.SerialPort, BluetoothCacheMode.Uncached);
                if (services.Services.Count == 0)
                {
                    return null;
                }

                service = services.Services[0];
                socket = new StreamSocket();
                await socket.ConnectAsync(service.ConnectionHostName, service.ConnectionServiceName);

                var writer = new DataWriter(socket.OutputStream);
                writer.WriteBytes(GaiaBattery.CreateReadRequest());
                await writer.StoreAsync();

                var reader = new DataReader(socket.InputStream) { InputStreamOptions = InputStreamOptions.Partial };
                var loaded = await reader.LoadAsync(64);
                if (loaded == 0)
                {
                    return null;
                }

                var buffer = new byte[loaded];
                reader.ReadBytes(buffer);
                return GaiaBattery.TryReadPercent(buffer);
            }
            catch (Exception)
            {
                return null;
            }
            finally
            {
                if (socket != null)
                {
                    socket.Dispose();
                }

                if (service != null)
                {
                    service.Dispose();
                }

                if (device != null)
                {
                    device.Dispose();
                }
            }
        }
    }
}
