using NokiaGadgets.Core;
using Windows.Storage;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;

namespace NokiaGadgets.Monitor;

internal sealed class WindowsNotificationWatcher
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);

    private readonly AppServiceNoticeClient _client;
    private readonly NotificationPresenceTracker _tracker = new();
    private readonly Dictionary<uint, WindowsNotificationNotice> _active = new();

    public WindowsNotificationWatcher(AppServiceNoticeClient client)
    {
        _client = client;
    }

    public async Task RunAsync()
    {
        while (Program.ShouldKeepRunning())
        {
            try
            {
                if (Program.IsBackgroundEnabled())
                {
                    await PollAsync().ConfigureAwait(false);
                }
            }
            catch (Exception exception)
            {
                Program.WriteError(exception);
            }

            await Task.Delay(RefreshInterval).ConfigureAwait(false);
        }
    }

    private async Task PollAsync()
    {
        var listener = UserNotificationListener.Current;
        var access = listener.GetAccessStatus();
        if (access != UserNotificationListenerAccessStatus.Allowed)
        {
            Program.WriteTrace("notification-listener=" + access);
            return;
        }

        var notifications = await listener.GetNotificationsAsync(NotificationKinds.Toast);
        var current = new Dictionary<uint, WindowsNotificationNotice>();
        foreach (var notification in notifications)
        {
            current[notification.Id] = Remember(notification);
        }

        var change = _tracker.Observe(current.Keys.ToList());
        foreach (var id in change.Started)
        {
            var notice = current[id];
            _active[id] = notice;
            Program.WriteTrace("windows-notification " + notice.AppId + " " + notice.AppName);
            await _client.SendAsync(notice).ConfigureAwait(false);
        }

        foreach (var id in change.Ended)
        {
            WindowsNotificationNotice? previous;
            if (!_active.TryGetValue(id, out previous) || previous == null)
            {
                previous = new WindowsNotificationNotice(string.Empty, string.Empty, id);
            }

            _active.Remove(id);
            var ended = new WindowsNotificationNotice(previous.AppId, previous.AppName, id, ended: true);
            Program.WriteTrace("windows-notification-ended " + ended.AppId + " " + ended.NotificationId);
            await _client.SendAsync(ended).ConfigureAwait(false);
        }

        foreach (var pair in current)
        {
            _active[pair.Key] = pair.Value;
        }

        var visibleAppIds = current.Values
            .Select(notice => notice.AppId)
            .Where(appId => !string.IsNullOrWhiteSpace(appId))
            .ToList();
        await _client.SendAsync(new WindowsNotificationSnapshotNotice(visibleAppIds)).ConfigureAwait(false);
    }

    private static WindowsNotificationNotice Remember(UserNotification notification)
    {
        try
        {
            var appId = notification.AppInfo == null ? string.Empty : notification.AppInfo.AppUserModelId;
            if (string.IsNullOrWhiteSpace(appId))
            {
                return new WindowsNotificationNotice(string.Empty, string.Empty, notification.Id);
            }

            var displayName = notification.AppInfo?.DisplayInfo == null
                ? string.Empty
                : notification.AppInfo.DisplayInfo.DisplayName;
            var notice = new WindowsNotificationNotice(appId, displayName, notification.Id);
            RememberCatalog(notice);
            return notice;
        }
        catch (Exception)
        {
            return new WindowsNotificationNotice(string.Empty, string.Empty, notification.Id);
        }
    }

    private static void RememberCatalog(WindowsNotificationNotice notice)
    {
        try
        {
            var path = Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                LocalSettingsConstants.NotificationAppsFileName);
            var current = File.Exists(path)
                ? NotificationAppCatalog.Decode(File.ReadAllText(path))
                : new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            var updated = NotificationAppCatalog.Remember(current, notice.AppId, notice.AppName);
            File.WriteAllText(path, NotificationAppCatalog.Encode(updated));
        }
        catch (Exception exception)
        {
            Program.WriteError(exception);
        }
    }
}
