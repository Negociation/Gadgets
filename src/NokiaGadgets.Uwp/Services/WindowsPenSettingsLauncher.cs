using System;
using System.Threading.Tasks;
using Windows.System;

namespace NokiaGadgets.Uwp.Services
{
    public static class WindowsPenSettingsLauncher
    {
        public static async Task OpenAsync(string uri)
        {
            if (string.IsNullOrWhiteSpace(uri))
            {
                return;
            }

            await Launcher.LaunchUriAsync(new Uri(uri));
        }
    }
}
