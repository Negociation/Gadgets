namespace NokiaGadgets.Core;

public static class AccessoryMonitorSchedule
{
    public const int IntervalMinutes = 15;
    public const string TaskName = "NokiaGadgetsAccessoryMonitor";
    public const string TaskEntryPoint = "NokiaGadgets.Background.AccessoryMonitorTask";
    public const string StartupTaskId = "NokiaGadgetsMonitorStartup";
    public const string SnapshotSettingsKey = "monitor:snapshots";
    public const string LastRunSettingsKey = "monitor:lastRunUtc";
    public const string AppServiceName = "com.gadgethello.nokiegadgets.monitor";
    public const string FullTrustExecutable = @"Monitor\NokiaGadgets.Monitor.exe";
    public const string ChangeKind = "accessory-changed";
    public const string WindowsNotificationKind = "windows-notification";
    public const string WindowsNotificationSnapshotKind = "windows-notification-snapshot";
    public const string TreasureTagAlertKind = "treasure-tag-alert";
}
