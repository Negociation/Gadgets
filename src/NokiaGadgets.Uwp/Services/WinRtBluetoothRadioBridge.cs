using System;
using System.IO;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using Windows.ApplicationModel;
using Windows.Foundation.Metadata;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Services
{
    public static class WinRtBluetoothRadioBridge
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);
        private const int MaxAttempts = 40;

        public static async Task ApplyAsync(BluetoothRadioAction action, string bluetoothAddress)
        {
            var requestId = Guid.NewGuid().ToString("N");
            var folder = ApplicationData.Current.LocalFolder.Path;
            var commandPath = Path.Combine(folder, LocalSettingsConstants.BluetoothRadioCommandFileName);
            var resultPath = Path.Combine(folder, LocalSettingsConstants.BluetoothRadioResultFileName);
            if (File.Exists(resultPath))
            {
                File.Delete(resultPath);
            }

            File.WriteAllText(
                commandPath,
                BluetoothRadioCommandCodec.Encode(new BluetoothRadioCommand(requestId, action, bluetoothAddress)));
            await EnsureMonitorAsync().ConfigureAwait(true);

            for (var attempt = 0; attempt < MaxAttempts; attempt++)
            {
                await Task.Delay(PollInterval).ConfigureAwait(true);
                if (!File.Exists(resultPath))
                {
                    continue;
                }

                string request;
                bool succeeded;
                string error;
                if (!BluetoothRadioCommandResult.TryDecode(File.ReadAllText(resultPath), out request, out succeeded, out error)
                    || !string.Equals(request, requestId, StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }

                File.Delete(resultPath);
                if (!succeeded)
                {
                    throw new InvalidOperationException(
                        string.IsNullOrWhiteSpace(error)
                            ? "Não foi possível alterar a conexão Bluetooth deste acessório."
                            : error);
                }

                return;
            }

            throw new InvalidOperationException("O monitor Bluetooth não respondeu a tempo.");
        }

        private static async Task EnsureMonitorAsync()
        {
            if (!ApiInformation.IsApiContractPresent("Windows.ApplicationModel.FullTrustAppContract", 1, 0))
            {
                throw new InvalidOperationException("O monitor Bluetooth não está disponível neste computador.");
            }

            await FullTrustProcessLauncher.LaunchFullTrustProcessForCurrentAppAsync();
        }
    }
}
