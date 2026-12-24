using System;
using System.Threading.Tasks;
using Windows.System;

namespace NokiaGadgets.Uwp.Services
{
    public static class WindowsBluetoothSettingsLauncher
    {
        public static async Task OpenAsync()
        {
            if (await Launcher.LaunchUriAsync(new Uri("ms-settings:bluetooth")))
            {
                return;
            }

            await Launcher.LaunchUriAsync(new Uri("ms-settings-bluetooth:"));
        }
    }
}
