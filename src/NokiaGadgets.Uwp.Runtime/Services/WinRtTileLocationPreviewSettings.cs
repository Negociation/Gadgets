using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtTileLocationPreviewSettings
    {
        public static bool IsEnabled()
        {
            var values = ApplicationData.Current.LocalSettings.Values;
            if (!values.ContainsKey(LocalSettingsConstants.TileLocationPreviewEnabled))
            {
                return TileLocationPreviewPreference.DefaultEnabled;
            }

            return TileLocationPreviewPreference.IsEnabled(
                values[LocalSettingsConstants.TileLocationPreviewEnabled]);
        }

        public static void SetEnabled(bool enabled)
        {
            ApplicationData.Current.LocalSettings.Values[LocalSettingsConstants.TileLocationPreviewEnabled] = enabled;
        }
    }
}
