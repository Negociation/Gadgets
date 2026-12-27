using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtAccessorySnapshotStore : IAccessorySnapshotStore, IAccessoryNotificationLockProvider
    {
        private const string LockFileName = "accessory-notifications.lock";

        public IAccessoryNotificationLock NotificationLock => SharedLock;

        public static IAccessoryNotificationLock SharedLock =>
            new FileAccessoryNotificationLock(Path.Combine(ApplicationData.Current.LocalFolder.Path, LockFileName));

        public AccessoryMonitorState Load()
        {
            var values = ApplicationData.Current.LocalSettings.Values;
            if (!values.ContainsKey(AccessoryMonitorSchedule.SnapshotSettingsKey) || values[AccessoryMonitorSchedule.SnapshotSettingsKey] == null)
            {
                return AccessoryMonitorState.Empty;
            }

            return AccessoryMonitorStateCodec.Decode(values[AccessoryMonitorSchedule.SnapshotSettingsKey].ToString());
        }

        public void Save(AccessoryMonitorState state)
        {
            ApplicationData.Current.LocalSettings.Values[AccessoryMonitorSchedule.SnapshotSettingsKey] = AccessoryMonitorStateCodec.Encode(state);
        }
    }
}
