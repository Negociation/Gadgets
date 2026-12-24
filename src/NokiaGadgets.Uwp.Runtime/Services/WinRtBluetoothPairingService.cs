using System;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Foundation;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtBluetoothPairingService : IBluetoothPairingService
    {
        public async Task<bool> PairAsync(UnpairedAccessory accessory)
        {
            if (accessory == null)
            {
                return false;
            }

            var info = await ResolveAsync(accessory).ConfigureAwait(true);
            if (info == null || info.Pairing == null)
            {
                return false;
            }

            if (info.Pairing.IsPaired)
            {
                return true;
            }

            var result = await info.Pairing.PairAsync();
            if (IsSuccess(result))
            {
                return true;
            }

            if (result != null && result.Status == DevicePairingResultStatus.RequiredHandlerNotRegistered)
            {
                return await PairWithHandlerAsync(info).ConfigureAwait(true);
            }

            return false;
        }

        private static bool IsSuccess(DevicePairingResult result)
        {
            return result != null
                && (result.Status == DevicePairingResultStatus.Paired
                    || result.Status == DevicePairingResultStatus.AlreadyPaired);
        }

        private static async Task<bool> PairWithHandlerAsync(DeviceInformation info)
        {
            var custom = info.Pairing.Custom;
            TypedEventHandler<DeviceInformationCustomPairing, DevicePairingRequestedEventArgs> handler =
                (sender, args) => args.Accept();
            custom.PairingRequested += handler;
            try
            {
                var kinds = DevicePairingKinds.ConfirmOnly
                    | DevicePairingKinds.ConfirmPinMatch
                    | DevicePairingKinds.ProvidePin
                    | DevicePairingKinds.DisplayPin;
                var result = await custom.PairAsync(kinds, DevicePairingProtectionLevel.None);
                return IsSuccess(result);
            }
            finally
            {
                custom.PairingRequested -= handler;
            }
        }

        private static async Task<DeviceInformation> ResolveAsync(UnpairedAccessory accessory)
        {
            if (!string.IsNullOrWhiteSpace(accessory.DeviceId))
            {
                try
                {
                    return await DeviceInformation.CreateFromIdAsync(accessory.DeviceId);
                }
                catch (Exception)
                {
                }
            }

            var address = ParseAddress(accessory.BluetoothAddress);
            var ble = await FindFirstAsync(BluetoothLEDevice.GetDeviceSelectorFromBluetoothAddress(address)).ConfigureAwait(true);
            if (ble != null)
            {
                return ble;
            }

            return await FindFirstAsync(BluetoothDevice.GetDeviceSelectorFromBluetoothAddress(address)).ConfigureAwait(true);
        }

        private static async Task<DeviceInformation> FindFirstAsync(string selector)
        {
            try
            {
                var devices = await DeviceInformation.FindAllAsync(selector);
                return devices.Count == 0 ? null : devices[0];
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static ulong ParseAddress(string bluetoothAddress)
        {
            var hex = ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty);
            return Convert.ToUInt64(hex, 16);
        }
    }
}
