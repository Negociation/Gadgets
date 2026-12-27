using System;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Foundation.Metadata;

namespace NokiaGadgets.Uwp.Services
{
    public static class WinRtGattSessions
    {
        public static bool SupportsBluetoothDeviceId =>
            ApiInformation.IsApiContractPresent(
                "Windows.Foundation.UniversalApiContract",
                GattSessionCompatibility.BluetoothDeviceIdContractVersion);

        public static async Task<GattSession> OpenAsync(BluetoothLEDevice device, GattDeviceService service = null)
        {
            return await GattSessionCompatibility.OpenWithAsyncFallbackAsync(
                SupportsBluetoothDeviceId,
                () => OpenFromDeviceAsync(device),
                () => service != null
                    ? Task.FromResult(service.Session)
                    : OpenFromAnyServiceAsync(device),
                exception => RuntimeDiagnosticLog.Write("gatt", exception))
                .ConfigureAwait(true);
        }

        private static async Task<GattSession> OpenFromDeviceAsync(BluetoothLEDevice device)
        {
            return await GattSession.FromDeviceIdAsync(device.BluetoothDeviceId);
        }

        private static async Task<GattSession> OpenFromAnyServiceAsync(BluetoothLEDevice device)
        {
            var candidates = new[]
            {
                NokiaUuids.NokiaConfig,
                NokiaUuids.ImmediateAlert,
                NokiaUuids.Battery
            };

            foreach (var uuid in candidates)
            {
                var result = await device.GetGattServicesForUuidAsync(uuid, BluetoothCacheMode.Cached);
                try
                {
                    if (result.Status == GattCommunicationStatus.Success && result.Services.Count > 0)
                    {
                        return result.Services[0].Session;
                    }
                }
                finally
                {
                    foreach (var service in result.Services)
                    {
                        service.Dispose();
                    }
                }
            }

            return null;
        }
    }
}
