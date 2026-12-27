using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Monitor;

internal sealed class BluetoothRadioCommandWatcher
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMilliseconds(250);

    public async Task RunAsync()
    {
        while (Program.ShouldKeepRunning())
        {
            try
            {
                ProcessPending();
            }
            catch (Exception exception)
            {
                Program.WriteError(exception);
            }

            await Task.Delay(RefreshInterval).ConfigureAwait(false);
        }
    }

    internal static bool HasPendingCommand()
    {
        try
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.BluetoothRadioCommandFileName);
            return File.Exists(path) && !string.IsNullOrWhiteSpace(File.ReadAllText(path));
        }
        catch (Exception)
        {
            return false;
        }
    }

    private static void ProcessPending()
    {
        var folder = ApplicationData.Current.LocalFolder.Path;
        var commandPath = Path.Combine(folder, LocalSettingsConstants.BluetoothRadioCommandFileName);
        if (!File.Exists(commandPath))
        {
            return;
        }

        var payload = File.ReadAllText(commandPath);
        var command = BluetoothRadioCommandCodec.TryDecode(payload);
        File.Delete(commandPath);
        if (command == null)
        {
            return;
        }

        var resultPath = Path.Combine(folder, LocalSettingsConstants.BluetoothRadioResultFileName);
        try
        {
            if (command.Action != BluetoothRadioAction.Connect)
            {
                BluetoothDisconnectHoldStore.Add(folder, command.BluetoothAddress);
                BluetoothAccessoryWatcher.ReleaseDevice(command.BluetoothAddress);
                TreasureTagGattAlertWatcher.ReleaseDevice(command.BluetoothAddress);
            }
            else
            {
                BluetoothDisconnectHoldStore.Remove(folder, command.BluetoothAddress);
            }

            switch (command.Action)
            {
                case BluetoothRadioAction.ReleaseBle:
                    ClassicBluetoothRadioController.DisconnectLowEnergy(command.BluetoothAddress);
                    break;
                case BluetoothRadioAction.DisconnectRemovedDevice:
                    ClassicBluetoothRadioController.DisconnectRemovedDevice(command.BluetoothAddress);
                    break;
                default:
                    ClassicBluetoothRadioController.Apply(command);
                    break;
            }

            File.WriteAllText(resultPath, BluetoothRadioCommandResult.Encode(command.RequestId, true, null));
            Program.WriteTrace("bluetooth-radio " + command.Action + " " + command.BluetoothAddress);
        }
        catch (Exception exception)
        {
            File.WriteAllText(resultPath, BluetoothRadioCommandResult.Encode(command.RequestId, false, exception.Message));
            Program.WriteError(exception);
        }
    }
}
