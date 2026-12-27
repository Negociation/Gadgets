using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.ApplicationModel;
using Windows.Foundation.Metadata;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Services
{
    public static class WinRtBluetoothRadioBridge
    {
        private static readonly TimeSpan PollInterval = TimeSpan.FromMilliseconds(200);
        private const int MaxAttempts = 40;
        private static readonly SemaphoreSlim CommandGate = new SemaphoreSlim(1, 1);

        public static async Task ApplyAsync(BluetoothRadioAction action, string bluetoothAddress)
        {
            await CommandGate.WaitAsync().ConfigureAwait(true);
            try
            {
                await ApplyCoreAsync(action, bluetoothAddress).ConfigureAwait(true);
            }
            finally
            {
                CommandGate.Release();
            }
        }

        private static async Task ApplyCoreAsync(BluetoothRadioAction action, string bluetoothAddress)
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
            try
            {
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
                    string payload;
                    try
                    {
                        payload = File.ReadAllText(resultPath);
                    }
                    catch (IOException)
                    {
                        // The Monitor may still be writing the result.
                        continue;
                    }

                    if (!BluetoothRadioCommandResult.TryDecode(payload, out request, out succeeded, out error)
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
            catch
            {
                RemovePendingCommand(commandPath, requestId);
                throw;
            }
        }

        private static void RemovePendingCommand(string commandPath, string requestId)
        {
            try
            {
                if (!File.Exists(commandPath))
                {
                    return;
                }

                var pending = BluetoothRadioCommandCodec.TryDecode(File.ReadAllText(commandPath));
                if (pending != null && string.Equals(pending.RequestId, requestId, StringComparison.OrdinalIgnoreCase))
                {
                    File.Delete(commandPath);
                }
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBluetoothRadioBridge.RemovePendingCommand", exception);
            }
        }

        private static async Task EnsureMonitorAsync()
        {
            if (WinRtMonitorHeartbeat.IsAlive())
            {
                return;
            }

            if (!ApiInformation.IsApiContractPresent("Windows.ApplicationModel.FullTrustAppContract", 1, 0))
            {
                throw new InvalidOperationException("O monitor Bluetooth não está disponível neste computador.");
            }

            await FullTrustProcessLauncher.LaunchFullTrustProcessForCurrentAppAsync();
        }
    }
}
