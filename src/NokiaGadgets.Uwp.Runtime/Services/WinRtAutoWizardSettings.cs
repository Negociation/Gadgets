using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtAutoWizardSettings
    {
        public static bool IsEnabled()
        {
            try
            {
                var path = FilePath();
                if (File.Exists(path))
                {
                    return AutoWizardPreference.IsEnabled(File.ReadAllText(path).Trim());
                }
            }
            catch (System.Exception)
            {
            }

            var values = ApplicationData.Current.LocalSettings.Values;
            if (values.ContainsKey(LocalSettingsConstants.AutoWizardEnabled))
            {
                var enabled = AutoWizardPreference.IsEnabled(values[LocalSettingsConstants.AutoWizardEnabled]);
                PublishFile(enabled);
                return enabled;
            }

            PublishFile(AutoWizardPreference.DefaultEnabled);
            return AutoWizardPreference.DefaultEnabled;
        }

        public static void SetEnabled(bool enabled)
        {
            ApplicationData.Current.LocalSettings.Values[LocalSettingsConstants.AutoWizardEnabled] = enabled;
            PublishFile(enabled);
        }

        public static void PublishFile(bool enabled)
        {
            try
            {
                File.WriteAllText(FilePath(), enabled ? "true" : "false");
            }
            catch (System.Exception)
            {
            }
        }

        private static string FilePath()
        {
            return Path.Combine(ApplicationData.Current.LocalFolder.Path, LocalSettingsConstants.AutoWizardEnabledFileName);
        }
    }
}
