using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtNotificationBlinkState
    {
        public static bool IsActive()
        {
            return NotificationBlinkActivity.IsActive(Read());
        }

        public static bool ShouldClearLatchedBlink()
        {
            return NotificationBlinkActivity.ShouldClearLatchedBlink(Read());
        }

        public static void SetActive(bool active)
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.NotificationBlinkActiveFileName);
            File.WriteAllText(path, NotificationBlinkActivity.Encode(active));
        }

        private static string Read()
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.NotificationBlinkActiveFileName);
            return File.Exists(path) ? File.ReadAllText(path) : string.Empty;
        }
    }
}
