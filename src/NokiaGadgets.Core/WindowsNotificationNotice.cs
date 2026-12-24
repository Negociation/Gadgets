namespace NokiaGadgets.Core;

public sealed class WindowsNotificationNotice
{
    public WindowsNotificationNotice(string appId, string appName, uint notificationId = 0, bool ended = false)
    {
        AppId = appId ?? string.Empty;
        AppName = NotificationAppCatalog.ResolveDisplayName(AppId, appName);
        NotificationId = notificationId;
        IsEnded = ended;
    }

    public string AppId { get; }

    public string AppName { get; }

    public uint NotificationId { get; }

    public bool IsEnded { get; }
}
