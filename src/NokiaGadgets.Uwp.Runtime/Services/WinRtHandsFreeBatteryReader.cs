using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Devices.Enumeration.Pnp;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtHandsFreeBatteryReader
    {
        private static readonly string[] RequestedProperties =
        {
            HandsFreeBattery.PropertyKey,
            HandsFreeBattery.BatteryLifeProperty,
            HandsFreeBattery.ContainerIdProperty,
            HandsFreeBattery.DeviceInstanceIdProperty
        };

        public async Task<IReadOnlyList<string>> ListAddressesAsync()
        {
            var addresses = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var queries = new List<Query>
            {
                new Query(PnpObjectType.Device, HandsFreeBattery.SystemClassSelector),
                new Query(PnpObjectType.DeviceInterface, HandsFreeBattery.InterfaceSelectors[0]),
                new Query(PnpObjectType.DeviceInterface, HandsFreeBattery.InterfaceSelectors[1])
            };

            foreach (var query in queries)
            {
                var found = await FindAsync(query, Array.Empty<string>()).ConfigureAwait(false);
                RuntimeDiagnosticLog.Write("hands-free", "list pnp=" + found.Count + " query=" + query.Filter);
                foreach (var device in found)
                {
                    var address = HandsFreeBattery.TryAddressFromDeviceId(device.Id);
                    if (address != null && seen.Add(address))
                    {
                        addresses.Add(address);
                    }
                }
            }

            RuntimeDiagnosticLog.Write("hands-free", "list addresses=" + addresses.Count);
            return addresses;
        }

        public async Task<IReadOnlyDictionary<string, int>> ReadByAddressAsync()
        {
            var batteries = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var containers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var containerBatteries = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            var queries = new List<Query>
            {
                new Query(PnpObjectType.Device, HandsFreeBattery.SystemClassSelector),
                new Query(PnpObjectType.Device, HandsFreeBattery.BluetoothClassSelector)
            };
            foreach (var selector in HandsFreeBattery.InterfaceSelectors)
            {
                queries.Add(new Query(PnpObjectType.DeviceInterface, selector));
            }

            foreach (var query in queries)
            {
                var found = await FindAsync(query, RequestedProperties).ConfigureAwait(false);
                RuntimeDiagnosticLog.Write("hands-free", "read pnp=" + found.Count + " query=" + query.Filter);
                foreach (var device in found)
                {
                    var address = HandsFreeBattery.TryBatteryAddressFromDeviceId(device.Id)
                        ?? HandsFreeBattery.TryBatteryAddressFromDeviceId(
                            Property(device.Properties, HandsFreeBattery.DeviceInstanceIdProperty) as string);
                    var container = ContainerKey(Property(device.Properties, HandsFreeBattery.ContainerIdProperty));
                    var percent = ReadPercent(device.Properties);

                    if (address != null && container != null)
                    {
                        containers[container] = address;
                    }

                    if (address != null)
                    {
                        seen.Add(address);
                        if (percent.HasValue && !batteries.ContainsKey(address))
                        {
                            batteries[address] = percent.Value;
                        }
                    }
                    else if (container != null && percent.HasValue)
                    {
                        containerBatteries[container] = percent.Value;
                    }
                }
            }

            foreach (var pair in containers)
            {
                if (batteries.ContainsKey(pair.Value))
                {
                    continue;
                }

                if (containerBatteries.TryGetValue(pair.Key, out var known))
                {
                    batteries[pair.Value] = known;
                    continue;
                }

                try
                {
                    var container = await PnpObject.CreateFromIdAsync(
                        PnpObjectType.DeviceContainer,
                        pair.Key,
                        new[] { HandsFreeBattery.PropertyKey, HandsFreeBattery.BatteryLifeProperty });
                    var percent = container == null ? null : ReadPercent(container.Properties);
                    if (percent.HasValue)
                    {
                        batteries[pair.Value] = percent.Value;
                        RuntimeDiagnosticLog.Write(
                            "hands-free",
                            "container addr=" + pair.Value + " battery=" + percent.Value);
                    }
                }
                catch (Exception exception)
                {
                    RuntimeDiagnosticLog.Write("hands-free", "container " + pair.Key + ": " + exception.Message);
                }
            }

            var summary = new List<string>();
            foreach (var address in seen)
            {
                summary.Add(address + "=" + (batteries.TryGetValue(address, out var value) ? value.ToString() : "null"));
            }

            RuntimeDiagnosticLog.Write("hands-free", "devices " + string.Join("; ", summary));
            return batteries;
        }

        public async Task<int?> ReadAsync(string bluetoothAddress)
        {
            var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            var batteries = await ReadByAddressAsync().ConfigureAwait(false);
            if (batteries.TryGetValue(address, out var percent))
            {
                return percent;
            }

            var numeric = Convert.ToUInt64(address.Replace(":", string.Empty), 16);
            var selectors = new[]
            {
                BluetoothDevice.GetDeviceSelectorFromBluetoothAddress(numeric),
                BluetoothLEDevice.GetDeviceSelectorFromBluetoothAddress(numeric)
            };
            foreach (var selector in selectors)
            {
                try
                {
                    var found = await DeviceInformation.FindAllAsync(
                        selector,
                        new[] { HandsFreeBattery.PropertyKey, HandsFreeBattery.BatteryLifeProperty });
                    foreach (var info in found)
                    {
                        var value = ReadPercent(info.Properties);
                        if (value.HasValue)
                        {
                            return value;
                        }
                    }
                }
                catch (Exception exception)
                {
                    RuntimeDiagnosticLog.Write("hands-free", exception);
                }
            }

            return null;
        }

        public static int? ReadPercent(IReadOnlyDictionary<string, object> properties)
        {
            return HandsFreeBattery.TryReadPercent(Property(properties, HandsFreeBattery.PropertyKey))
                ?? HandsFreeBattery.TryReadPercent(Property(properties, HandsFreeBattery.BatteryLifeProperty));
        }

        private static async Task<IReadOnlyList<PnpObject>> FindAsync(Query query, string[] properties)
        {
            try
            {
                return await PnpObject.FindAllAsync(query.Type, properties, query.Filter);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write(
                    "hands-free",
                    "query failed " + query.Filter + ": " + exception.GetType().Name + " " + exception.Message);
                if (properties.Length > 0)
                {
                    try
                    {
                        return await PnpObject.FindAllAsync(
                            query.Type,
                            new[] { HandsFreeBattery.PropertyKey },
                            query.Filter);
                    }
                    catch (Exception retryException)
                    {
                        RuntimeDiagnosticLog.Write("hands-free", retryException);
                    }
                }

                return Array.Empty<PnpObject>();
            }
        }

        private static object Property(IReadOnlyDictionary<string, object> properties, string key)
        {
            object value;
            return properties != null && properties.TryGetValue(key, out value) ? value : null;
        }

        private static string ContainerKey(object value)
        {
            if (value is Guid guid)
            {
                return guid == Guid.Empty ? null : guid.ToString("B");
            }

            var text = value as string;
            if (!string.IsNullOrWhiteSpace(text) && Guid.TryParse(text, out var parsed) && parsed != Guid.Empty)
            {
                return parsed.ToString("B");
            }

            return null;
        }

        private sealed class Query
        {
            public Query(PnpObjectType type, string filter)
            {
                Type = type;
                Filter = filter;
            }

            public PnpObjectType Type { get; }
            public string Filter { get; }
        }
    }
}
