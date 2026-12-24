using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.Advertisement;
using Windows.Devices.Enumeration;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtUnpairedAccessoryScanner : IUnpairedAccessoryScanner
    {
        private const string DeviceAddressProperty = "System.Devices.Aep.DeviceAddress";
        private static readonly TimeSpan AdvertisementWindow = TimeSpan.FromSeconds(6);
        private static readonly Regex AddressPattern = new Regex(
            "([0-9A-Fa-f]{2}[:-]){5}[0-9A-Fa-f]{2}",
            RegexOptions.CultureInvariant);

        public async Task<IReadOnlyList<UnpairedAccessory>> FindNearbyAsync()
        {
            var found = new Dictionary<string, UnpairedAccessory>(StringComparer.OrdinalIgnoreCase);
            await CollectSelectorAsync(found, BluetoothDevice.GetDeviceSelectorFromPairingState(false)).ConfigureAwait(true);
            await CollectSelectorAsync(found, BluetoothLEDevice.GetDeviceSelectorFromPairingState(false)).ConfigureAwait(true);
            await CollectAdvertisementsAsync(found).ConfigureAwait(true);

            return found.Values
                .Where(item => UnpairedAccessoryDiscovery.ShouldList(item.Name, item.IsBluetoothAudio))
                .OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(item => item.BluetoothAddress, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static async Task CollectSelectorAsync(
            IDictionary<string, UnpairedAccessory> found,
            string selector)
        {
            try
            {
                var devices = await FindAllWithTimeoutAsync(selector);
                foreach (var info in devices)
                {
                    await AddFromInformationAsync(found, info).ConfigureAwait(true);
                }
            }
            catch (Exception)
            {
            }
        }

        private static async Task AddFromInformationAsync(
            IDictionary<string, UnpairedAccessory> found,
            DeviceInformation info)
        {
            if (info == null)
            {
                return;
            }

            var address = ReadAddress(info);
            if (string.IsNullOrWhiteSpace(address))
            {
                return;
            }

            var name = info.Name ?? string.Empty;
            var isBluetoothAudio = await LooksLikeBluetoothAudioAsync(info).ConfigureAwait(true);
            found[address] = new UnpairedAccessory(info.Id, address, name, isBluetoothAudio);
        }

        private static async Task<bool> LooksLikeBluetoothAudioAsync(DeviceInformation info)
        {
            try
            {
                var classic = await BluetoothDevice.FromIdAsync(info.Id);
                if (classic == null)
                {
                    return false;
                }

                var raw = classic.ClassOfDevice == null ? (uint?)null : classic.ClassOfDevice.RawValue;
                classic.Dispose();
                return GenericAudioDiscovery.IsBluetoothAudio(raw, hasHandsFree: false, hasAudioEndpoint: false);
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static string ReadAddress(DeviceInformation info)
        {
            if (info.Properties != null
                && info.Properties.ContainsKey(DeviceAddressProperty)
                && info.Properties[DeviceAddressProperty] != null)
            {
                var propertyAddress = info.Properties[DeviceAddressProperty].ToString();
                if (!string.IsNullOrWhiteSpace(propertyAddress))
                {
                    return ConnectedDevice.NormalizeAddress(propertyAddress);
                }
            }

            var match = AddressPattern.Match(info.Id ?? string.Empty);
            if (!match.Success)
            {
                return string.Empty;
            }

            return ConnectedDevice.NormalizeAddress(match.Value);
        }

        private static async Task CollectAdvertisementsAsync(IDictionary<string, UnpairedAccessory> found)
        {
            var watcher = new BluetoothLEAdvertisementWatcher
            {
                ScanningMode = BluetoothLEScanningMode.Active
            };
            var discovered = new Dictionary<ulong, string>();
            var discoveredGate = new object();
            watcher.Received += (sender, args) =>
            {
                var name = args.Advertisement == null ? string.Empty : args.Advertisement.LocalName;
                if (string.IsNullOrWhiteSpace(name))
                {
                    return;
                }

                lock (discoveredGate)
                {
                    discovered[args.BluetoothAddress] = name;
                }
            };

            try
            {
                watcher.Start();
                await Task.Delay(AdvertisementWindow).ConfigureAwait(true);
            }
            catch (Exception)
            {
            }
            finally
            {
                try
                {
                    watcher.Stop();
                }
                catch (Exception)
                {
                }
            }

            List<KeyValuePair<ulong, string>> advertisements;
            lock (discoveredGate)
            {
                advertisements = discovered.ToList();
            }

            foreach (var entry in advertisements)
            {
                var address = FormatAddress(entry.Key);
                if (found.ContainsKey(address))
                {
                    continue;
                }

                var deviceId = await ResolveLeDeviceIdAsync(entry.Key).ConfigureAwait(true);
                found[address] = new UnpairedAccessory(deviceId, address, entry.Value);
            }
        }

        private static async Task<string> ResolveLeDeviceIdAsync(ulong bluetoothAddress)
        {
            try
            {
                var selector = BluetoothLEDevice.GetDeviceSelectorFromBluetoothAddress(bluetoothAddress);
                var devices = await FindAllWithTimeoutAsync(selector);
                if (devices.Count > 0)
                {
                    return devices[0].Id;
                }
            }
            catch (Exception)
            {
            }

            return string.Empty;
        }

        private static async Task<IReadOnlyList<DeviceInformation>> FindAllWithTimeoutAsync(string selector)
        {
            var findTask = DeviceInformation.FindAllAsync(selector, new[] { DeviceAddressProperty }).AsTask();
            var completed = await Task.WhenAny(findTask, Task.Delay(TimeSpan.FromSeconds(8))).ConfigureAwait(true);
            if (completed != findTask)
            {
                return Array.Empty<DeviceInformation>();
            }

            return await findTask.ConfigureAwait(true);
        }

        private static string FormatAddress(ulong bluetoothAddress)
        {
            return ConnectedDevice.NormalizeAddress(bluetoothAddress.ToString("X12"));
        }
    }
}
