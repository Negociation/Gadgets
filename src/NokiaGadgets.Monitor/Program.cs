using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Monitor;

internal static class Program
{
    [STAThread]
    private static async Task Main()
    {
        using var mutex = new Mutex(true, @"Local\NokiaGadgets.Monitor", out var created);
        if (!created)
        {
            return;
        }

        try
        {
            SQLitePCL.Batteries_V2.Init();
            if (!ShouldKeepRunning())
            {
                return;
            }

            var client = new AppServiceNoticeClient();
            var watcher = new BluetoothAccessoryWatcher(client);
            var notifications = new WindowsNotificationWatcher(client);
            var focusAssist = new FocusAssistWatcher();
            var autoWizard = new AutoWizardConnectionWatcher();
            var radioCommands = new BluetoothRadioCommandWatcher();
            var treasureAlerts = new TreasureTagGattAlertWatcher(client);
            var audioEndpoints = new AudioEndpointWatcher(client);
            await Task.WhenAll(
                watcher.RunAsync(),
                notifications.RunAsync(),
                focusAssist.RunAsync(),
                autoWizard.RunAsync(),
                radioCommands.RunAsync(),
                treasureAlerts.RunAsync(),
                audioEndpoints.RunAsync(),
                WriteHeartbeatAsync()).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            WriteError(exception);
        }
    }

    private static async Task WriteHeartbeatAsync()
    {
        while (ShouldKeepRunning())
        {
            try
            {
                var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, MonitorHeartbeat.FileName);
                File.WriteAllText(path, DateTime.UtcNow.ToString("o"));
            }
            catch (Exception exception)
            {
                WriteError(exception);
            }

            await Task.Delay(TimeSpan.FromSeconds(2)).ConfigureAwait(false);
        }
    }

    internal static bool ShouldKeepRunning()
    {
        return MonitorKeepAlivePolicy.ShouldKeepRunning(IsBackgroundEnabled(), IsAutoWizardEnabled(), IsUiOpen())
            || BluetoothRadioCommandWatcher.HasPendingCommand();
    }

    internal static bool IsBackgroundEnabled()
    {
        try
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.BackgroundEnabledFileName);
            if (!File.Exists(path))
            {
                return BackgroundExecutionPreference.DefaultEnabled;
            }

            return BackgroundExecutionPreference.IsEnabled(File.ReadAllText(path).Trim());
        }
        catch (Exception exception)
        {
            WriteError(exception);
            return false;
        }
    }

    internal static bool IsUiOpen()
    {
        try
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.UiOpenFileName);
            if (!File.Exists(path))
            {
                return false;
            }

            return BackgroundExecutionPreference.IsEnabled(File.ReadAllText(path).Trim());
        }
        catch (Exception exception)
        {
            WriteError(exception);
            return false;
        }
    }

    internal static bool ShouldWatchAccessories()
    {
        return IsBackgroundEnabled() || IsUiOpen();
    }

    internal static bool IsAutoWizardEnabled()
    {
        try
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.AutoWizardEnabledFileName);
            if (!File.Exists(path))
            {
                return AutoWizardPreference.DefaultEnabled;
            }

            return AutoWizardPreference.IsEnabled(File.ReadAllText(path).Trim());
        }
        catch (Exception exception)
        {
            WriteError(exception);
            return AutoWizardPreference.DefaultEnabled;
        }
    }

    internal static void WriteError(Exception exception)
    {
        try
        {
            var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, "monitor-desktop-error.txt");
            File.WriteAllText(path, exception.ToString());
        }
        catch (Exception)
        {
        }
    }

    internal static void WriteTrace(string message)
    {
        try
        {
            var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, "monitor-desktop-trace.txt");
            File.AppendAllText(path, DateTime.Now.ToString("HH:mm:ss") + " " + message + Environment.NewLine);
        }
        catch (Exception)
        {
        }
    }
}
