using NokiaGadgets.Core;

namespace NokiaGadgets.Monitor;

internal sealed class DesktopMonitorComposition
{
    public DesktopMonitorComposition()
    {
        var platform = MonitoringPlatformSelector.Select(isDesktop: true, modernEnabled: false);
        if (platform != MonitoringPlatform.Desktop)
        {
            throw new InvalidOperationException("O Monitor desktop requer a plataforma Desktop.");
        }

        var client = new AppServiceNoticeClient();
        IAccessoryBatteryReader battery = new MonitorBatteryReader();
        Watcher = new BluetoothAccessoryWatcher(client, battery);
        Notifications = new WindowsNotificationWatcher(client);
        TreasureAlerts = new TreasureTagGattAlertWatcher(client);
        AudioEndpoints = new AudioEndpointWatcher(client);
        AutoWizard = new AutoWizardConnectionWatcher();
    }

    public BluetoothAccessoryWatcher Watcher { get; }
    public WindowsNotificationWatcher Notifications { get; }
    public TreasureTagGattAlertWatcher TreasureAlerts { get; }
    public AudioEndpointWatcher AudioEndpoints { get; }
    public AutoWizardConnectionWatcher AutoWizard { get; }
}
