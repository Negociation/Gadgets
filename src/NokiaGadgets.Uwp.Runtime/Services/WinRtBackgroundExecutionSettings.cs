using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtBackgroundExecutionSettings
    {
        private static readonly ILocalSettings Settings = new WinRtLocalSettings();

        public static bool IsEnabled()
        {
            if (!Settings.Contains(LocalSettingsConstants.RunInBackgroundEnabled))
            {
                PublishFile(BackgroundExecutionPreference.DefaultEnabled);
                return BackgroundExecutionPreference.DefaultEnabled;
            }

            var enabled = BackgroundExecutionPreference.IsEnabled(Settings.Get(LocalSettingsConstants.RunInBackgroundEnabled));
            PublishFile(enabled);
            return enabled;
        }

        public static void SetEnabled(bool enabled)
        {
            Settings.Set(LocalSettingsConstants.RunInBackgroundEnabled, enabled);
            PublishFile(enabled);
        }

        public static void PublishFile(bool enabled)
        {
            try
            {
                var path = Path.Combine(
                    ApplicationData.Current.LocalFolder.Path,
                    LocalSettingsConstants.BackgroundEnabledFileName);
                File.WriteAllText(path, enabled ? "true" : "false");
            }
            catch (System.Exception)
            {
            }
        }
    }
}
