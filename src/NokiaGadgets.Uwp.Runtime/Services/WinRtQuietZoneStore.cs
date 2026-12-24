using System;
using System.Collections.Generic;
using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtQuietZoneStore : IQuietZoneStore
    {
        public IReadOnlyList<string> Load(string bluetoothAddress)
        {
            var zones = QuietZoneStoreCodec.Decode(ReadFile());
            if (string.IsNullOrWhiteSpace(bluetoothAddress)
                || !zones.TryGetValue(bluetoothAddress, out var ssids))
            {
                return Array.Empty<string>();
            }

            return ssids;
        }

        public void Save(string bluetoothAddress, IEnumerable<string> ssids)
        {
            if (string.IsNullOrWhiteSpace(bluetoothAddress))
            {
                return;
            }

            var zones = new Dictionary<string, IReadOnlyList<string>>(
                QuietZoneStoreCodec.Decode(ReadFile()),
                StringComparer.OrdinalIgnoreCase)
            {
                [bluetoothAddress] = QuietZoneNetworkList.Normalize(ssids)
            };
            WriteFile(QuietZoneStoreCodec.Encode(zones));
        }

        private static string ReadFile()
        {
            var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, LocalSettingsConstants.QuietZonesFileName);
            return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        }

        private static void WriteFile(string content)
        {
            var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, LocalSettingsConstants.QuietZonesFileName);
            File.WriteAllText(path, content ?? string.Empty);
        }
    }
}
