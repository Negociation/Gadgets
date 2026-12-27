using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Runtime.Services;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtDeviceOptionSettings : IDeviceOptionSettings, IDeviceOptionSettingsBatch
    {
        private static readonly ILocalSettings Settings = new WinRtLocalSettings();

        public string Read(string bluetoothAddress, string optionId, string fallback)
        {
            WinRtDeviceStoreFactory.ClearPendingSettings();
            var key = DeviceNotificationSettingsKey.For(bluetoothAddress, optionId);
            string stored = null;
            var found = IsNotificationOption(optionId)
                && WinRtLocalFolderNotificationSettings.TryRead(key, out stored);
            return ReadStored(bluetoothAddress, optionId, key, found, stored, fallback);
        }

        public System.Collections.Generic.IReadOnlyDictionary<string, string> ReadMany(
            System.Collections.Generic.IEnumerable<string> bluetoothAddresses,
            string optionId,
            string fallback)
        {
            WinRtDeviceStoreFactory.ClearPendingSettings();
            var notifications = IsNotificationOption(optionId)
                ? WinRtLocalFolderNotificationSettings.ReadAll()
                : null;
            var result = new System.Collections.Generic.Dictionary<string, string>(System.StringComparer.OrdinalIgnoreCase);
            foreach (var address in bluetoothAddresses)
            {
                var key = DeviceNotificationSettingsKey.For(address, optionId);
                string stored = null;
                var found = notifications != null
                    && notifications.TryGetValue(key, out stored)
                    && stored != null;
                result[address] = ReadStored(address, optionId, key, found, stored, fallback);
            }

            return result;
        }

        private string ReadStored(string bluetoothAddress, string optionId, string key, bool found, string stored, string fallback)
        {
            if (found)
            {
                return PersistMigrated(bluetoothAddress, optionId, stored);
            }

            if (Settings.Contains(key) && Settings.Get(key) != null)
            {
                return PersistMigrated(bluetoothAddress, optionId, Settings.Get(key).ToString());
            }

            return fallback;
        }

        public void Save(string bluetoothAddress, string optionId, string value)
        {
            WinRtDeviceStoreFactory.ClearPendingSettings();
            var key = DeviceNotificationSettingsKey.For(bluetoothAddress, optionId);
            var stored = DeviceChoiceIds.Migrate(value);
            Settings.Set(key, stored);
            if (IsNotificationOption(optionId))
            {
                WinRtLocalFolderNotificationSettings.Save(key, stored);
            }
        }

        private string PersistMigrated(string bluetoothAddress, string optionId, string stored)
        {
            var migrated = DeviceChoiceIds.Migrate(stored);
            if (DeviceChoiceIds.NeedsMigration(stored))
            {
                Save(bluetoothAddress, optionId, migrated);
            }

            return migrated;
        }

        private static bool IsNotificationOption(string optionId)
        {
            return optionId == DeviceNotificationCatalog.ConnectOptionId
                || optionId == DeviceNotificationCatalog.BatteryLowOptionId
                || optionId == DeviceNotificationCatalog.LedOptionId
                || optionId == DeviceNotificationCatalog.MuteOptionId
                || optionId == DeviceNotificationCatalog.TagAlertOptionId
                || optionId == DeviceNotificationCatalog.FocusOptionId;
        }
    }
}
