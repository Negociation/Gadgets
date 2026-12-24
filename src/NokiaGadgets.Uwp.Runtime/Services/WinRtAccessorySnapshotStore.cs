using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtAccessorySnapshotStore : IAccessorySnapshotStore
    {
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
