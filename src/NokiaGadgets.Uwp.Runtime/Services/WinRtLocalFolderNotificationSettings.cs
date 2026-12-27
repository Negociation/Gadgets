using System;
using System.Collections.Generic;
using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtLocalFolderNotificationSettings
    {
        public static bool TryRead(string key, out string value)
        {
            value = null;
            if (string.IsNullOrWhiteSpace(key))
            {
                return false;
            }

            var values = Load();
            string stored;
            if (!values.TryGetValue(key, out stored) || stored == null)
            {
                return false;
            }

            value = stored;
            return true;
        }

        public static void Save(string key, string value)
        {
            if (string.IsNullOrWhiteSpace(key))
            {
                return;
            }

            var values = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var pair in Load())
            {
                values[pair.Key] = pair.Value;
            }

            values[key] = value ?? string.Empty;
            File.WriteAllText(FilePath(), DeviceNotificationSettingsCodec.Encode(values));
        }

        public static IReadOnlyDictionary<string, string> ReadAll()
        {
            return Load();
        }

        private static IReadOnlyDictionary<string, string> Load()
        {
            var path = FilePath();
            if (!File.Exists(path))
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            return DeviceNotificationSettingsCodec.Decode(File.ReadAllText(path));
        }

        private static string FilePath()
        {
            return Path.Combine(ApplicationData.Current.LocalFolder.Path, LocalSettingsConstants.NotificationSettingsFileName);
        }
    }
}
