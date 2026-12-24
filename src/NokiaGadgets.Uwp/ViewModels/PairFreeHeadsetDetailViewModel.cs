using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class PairFreeHeadsetDetailViewModel : DeviceDetailViewModel
    {
        public PairFreeHeadsetDetailViewModel(
            DeviceCatalogService catalog,
            IGattAccessoryClient gatt,
            IBluetoothConnectionController connections,
            ILiveTilesService liveTiles,
            IAccessoryNotificationService notifications,
            IDeviceOptionSettings settings,
            ChargerBlinkWriter blink,
            INotificationExclusionHistoryStore exclusionHistory,
            ILastKnownLocationStore locations,
            IDialogService dialogs,
            INotificationAppIconLoader icons,
            ITreasureTagReminderStore reminderIcons)
            : base(
                catalog,
                gatt,
                connections,
                liveTiles,
                notifications,
                settings,
                blink,
                exclusionHistory,
                locations,
                dialogs,
                icons,
                reminderIcons)
        {
        }

        public override async Task LoadAsync()
        {
            await LoadFromParentAsync();
            await LoadStandardIdentityAsync();
        }

        public override async Task ReloadAsync()
        {
            await ReloadFromParentAsync();
            await LoadStandardIdentityAsync();
        }

        private Task LoadFromParentAsync()
        {
            return base.LoadAsync();
        }

        private Task ReloadFromParentAsync()
        {
            return base.ReloadAsync();
        }

        private async Task LoadStandardIdentityAsync()
        {
            if (Page == null)
            {
                return;
            }

            var serial = await ReadAsync(NokiaUuids.SerialNumber);
            var firmware = await ReadAsync(NokiaUuids.FirmwareRevision);
            if (!string.IsNullOrWhiteSpace(serial) || !string.IsNullOrWhiteSpace(firmware))
            {
                Page.ApplyIdentity(serial, firmware, null);
            }
        }

        private async Task<string> ReadAsync(System.Guid characteristicUuid)
        {
            try
            {
                return await Gatt.ReadStringAsync(Address, NokiaUuids.DeviceInformation, characteristicUuid);
            }
            catch (System.Exception)
            {
                return null;
            }
        }
    }
}
