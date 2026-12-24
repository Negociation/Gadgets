using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class SurfaceAccessoryDetailViewModel : DeviceDetailViewModel
    {
        public SurfaceAccessoryDetailViewModel(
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
            await LoadIdentityAsync();
            await LoadCustomizeAsync(DisplayNameOrHardware());
        }

        public override async Task ReloadAsync()
        {
            await ReloadFromParentAsync();
            await LoadIdentityAsync();
            await LoadCustomizeAsync(DisplayNameOrHardware());
        }

        private Task LoadFromParentAsync()
        {
            return base.LoadAsync();
        }

        private Task ReloadFromParentAsync()
        {
            return base.ReloadAsync();
        }

        private Task LoadIdentityAsync()
        {
            return LoadSurfaceIdentityAsync();
        }
    }
}
