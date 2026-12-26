using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Runtime.Services;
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
                RuntimeDiagnosticLog.Write("hands-free", "list pnp=" + found.Count);
                foreach (var device in found)
                {
                    var address = HandsFreeBattery.TryAddressFromDeviceId(device.Id);
                    if (address != null)
                    {
                        addresses.Add(address);
                    }
                }

                RuntimeDiagnosticLog.Write("hands-free", "list addresses=" + addresses.Count);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("hands-free", exception);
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
                RuntimeDiagnosticLog.Write("hands-free", "read pnp=" + found.Count);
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
                    RuntimeDiagnosticLog.Write(
                        "hands-free",
                        "addr=" + address + " battery=" + (percent.HasValue ? percent.Value.ToString() : "null"));
                    if (percent != null)
                    {
                        batteries[address] = percent.Value;
                    }
                }
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("hands-free", exception);
                return batteries;
            }

            return batteries;
        }
    }
}
