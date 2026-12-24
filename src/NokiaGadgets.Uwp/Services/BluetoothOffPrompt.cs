using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.Services
{
    public static class BluetoothOffPrompt
    {
        public static async Task<bool> AllowConnectAsync(IDialogService dialogs)
        {
            var radio = WinRtBluetoothRadioMonitor.Shared;
            await radio.RefreshNowAsync().ConfigureAwait(true);
            if (!BluetoothRadioOffPolicy.InterceptsConnect(radio.IsOn))
            {
                return true;
            }

            if (dialogs == null || !await dialogs.ConfirmBluetoothOffAsync().ConfigureAwait(true))
            {
                return false;
            }

            return await TurnOnOrOpenSettingsAsync().ConfigureAwait(true);
        }

        public static async Task<bool> TurnOnOrOpenSettingsAsync()
        {
            var radio = WinRtBluetoothRadioMonitor.Shared;
            await radio.RefreshNowAsync().ConfigureAwait(true);
            if (radio.IsOn)
            {
                return true;
            }

            if (await radio.TryTurnOnAsync().ConfigureAwait(true))
            {
                return true;
            }

            await WindowsBluetoothSettingsLauncher.OpenAsync().ConfigureAwait(true);
            await radio.RefreshNowAsync().ConfigureAwait(true);
            return radio.IsOn;
        }
    }
}
