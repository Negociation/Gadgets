using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Runtime.Services;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtDeviceOptionSettings : IDeviceOptionSettings
    {
        private static readonly ILocalSettings Settings = new WinRtLocalSettings();

        public string Read(string bluetoothAddress, string optionId, string fallback)
        {
            WinRtDeviceStoreFactory.ClearPendingSettings();
            var key = DeviceNotificationSettingsKey.For(bluetoothAddress, optionId);
            string stored;
            if (IsNotificationOption(optionId) && WinRtLocalFolderNotificationSettings.TryRead(key, out stored))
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
