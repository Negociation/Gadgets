using System;
using System.Collections.Generic;
using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtNotificationInclusionStore
    {
        public static IReadOnlyList<string> Load(string bluetoothAddress)
        {
            var lists = QuietZoneStoreCodec.Decode(ReadFile());
            if (string.IsNullOrWhiteSpace(bluetoothAddress)
                || !lists.TryGetValue(bluetoothAddress, out var appIds))
            {
                return Array.Empty<string>();
            }

            return appIds;
        }

        public static void Save(string bluetoothAddress, IEnumerable<string> appIds)
        {
            if (string.IsNullOrWhiteSpace(bluetoothAddress))
            {
                return;
            }

            var lists = new Dictionary<string, IReadOnlyList<string>>(
                QuietZoneStoreCodec.Decode(ReadFile()),
                StringComparer.OrdinalIgnoreCase)
            {
                [bluetoothAddress] = NotificationExclusionList.Decode(NotificationExclusionList.Encode(appIds))
            };
            WriteFile(QuietZoneStoreCodec.Encode(lists));
        }

        private static string ReadFile()
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.NotificationInclusionsFileName);
            return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        }

        private static void WriteFile(string content)
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.NotificationInclusionsFileName);
            File.WriteAllText(path, content ?? string.Empty);
        }
    }
}
