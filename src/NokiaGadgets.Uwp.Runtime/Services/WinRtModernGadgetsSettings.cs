using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtModernGadgetsSettings
    {
        public static bool IsEnabled()
        {
            try
            {
                var path = FilePath();
                if (File.Exists(path))
                {
                    return ModernGadgetsPreference.IsEnabled(File.ReadAllText(path).Trim());
                }
            }
            catch (System.Exception)
            {
            }

            var values = ApplicationData.Current.LocalSettings.Values;
            if (values.ContainsKey(LocalSettingsConstants.ModernGadgetsEnabled))
            {
                var enabled = ModernGadgetsPreference.IsEnabled(values[LocalSettingsConstants.ModernGadgetsEnabled]);
                PublishFile(enabled);
                return enabled;
            }

            PublishFile(ModernGadgetsPreference.DefaultEnabled);
            return ModernGadgetsPreference.DefaultEnabled;
        }

        public static void SetEnabled(bool enabled)
        {
            ApplicationData.Current.LocalSettings.Values[LocalSettingsConstants.ModernGadgetsEnabled] = enabled;
            PublishFile(enabled);
        }

        public static void PublishFile(bool enabled)
        {
            var payload = enabled ? "true" : "false";
            try
            {
                File.WriteAllText(FilePath(), payload);
            }
            catch (System.Exception)
            {
            }

            try
            {
                var mailbox = DeviceHubServiceContract.MailboxFolder;
                if (!Directory.Exists(mailbox))
                {
                    Directory.CreateDirectory(mailbox);
                }

                File.WriteAllText(DeviceHubServiceContract.MailboxTogglePath, payload);
            }
            catch (System.Exception)
            {
            }
        }

        private static string FilePath()
        {
            return Path.Combine(ApplicationData.Current.LocalFolder.Path, LocalSettingsConstants.ModernGadgetsEnabledFileName);
        }
    }
}
