using System;
using System.Collections.Generic;
using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtNotificationExclusionStore
    {
        public static IReadOnlyDictionary<string, string> LoadApps()
        {
            return NotificationAppCatalog.Decode(ReadFile(LocalSettingsConstants.NotificationAppsFileName));
        }

        public static void SaveApps(IReadOnlyDictionary<string, string> apps)
        {
            WriteFile(LocalSettingsConstants.NotificationAppsFileName, NotificationAppCatalog.Encode(apps));
        }

        public static void RememberApp(string appId, string appName)
        {
            SaveApps(NotificationAppCatalog.Remember(LoadApps(), appId, appName));
        }

        public static IReadOnlyList<string> LoadExclusions()
        {
            return NotificationExclusionList.Decode(ReadFile(LocalSettingsConstants.NotificationExclusionsFileName));
        }

        public static void SaveExclusions(IEnumerable<string> appIds)
        {
            WriteFile(LocalSettingsConstants.NotificationExclusionsFileName, NotificationExclusionList.Encode(appIds));
        }

        private static string ReadFile(string fileName)
        {
            var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, fileName);
            return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        }

        private static void WriteFile(string fileName, string content)
        {
            var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, fileName);
            File.WriteAllText(path, content ?? string.Empty);
        }
    }
}
