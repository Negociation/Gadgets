using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Services
{
    public static class WinRtUiOpenSettings
    {
        public static void SetOpen(bool isOpen)
        {
            try
            {
                var path = Path.Combine(
                    ApplicationData.Current.LocalFolder.Path,
                    LocalSettingsConstants.UiOpenFileName);
                File.WriteAllText(path, isOpen ? "true" : "false");
            }
            catch (System.Exception)
            {
            }
        }

        public static bool IsOpen()
        {
            try
            {
                var path = Path.Combine(
                    ApplicationData.Current.LocalFolder.Path,
                    LocalSettingsConstants.UiOpenFileName);
                return File.Exists(path)
                    && BackgroundExecutionPreference.IsEnabled(File.ReadAllText(path).Trim());
            }
            catch (System.Exception)
            {
                return false;
            }
        }
    }
}
