using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using Windows.Devices.Enumeration.Pnp;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtHandsFreeBatteryReader
    {
        private const string SystemClassSelector =
            "System.Devices.ClassGuid:=\"{4D36E97D-E325-11CE-BFC1-08002BE10318}\"";

        public async Task<IReadOnlyList<string>> ListAddressesAsync()
        {
            var addresses = new List<string>();
            try
            {
                var found = await PnpObject.FindAllAsync(
                    PnpObjectType.Device,
                    Array.Empty<string>(),
                    SystemClassSelector);
                foreach (var device in found)
                {
                    var address = HandsFreeBattery.TryAddressFromDeviceId(device.Id);
                    if (address != null)
                    {
                        addresses.Add(address);
                    }
                }
            }
            catch (Exception)
            {
                return addresses;
            }

            return addresses;
        }

        public async Task<IReadOnlyDictionary<string, int>> ReadByAddressAsync()
        {
            var batteries = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            try
            {
                var found = await PnpObject.FindAllAsync(
                    PnpObjectType.Device,
                    new[] { HandsFreeBattery.PropertyKey },
                    SystemClassSelector);
                foreach (var device in found)
                {
                    var address = HandsFreeBattery.TryAddressFromDeviceId(device.Id);
                    if (address == null)
                    {
                        continue;
                    }

                    object raw = null;
                    if (device.Properties != null && device.Properties.ContainsKey(HandsFreeBattery.PropertyKey))
                    {
                        raw = device.Properties[HandsFreeBattery.PropertyKey];
                    }

                    var percent = HandsFreeBattery.TryReadPercent(raw);
                    if (percent != null)
                    {
                        batteries[address] = percent.Value;
                    }
                }
            }
            catch (Exception)
            {
                return batteries;
            }

            return batteries;
        }
    }
}
