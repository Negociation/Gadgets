using System;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class WizardPageViewModel : Observable
    {
        private readonly DeviceCatalogService _catalog;
        private readonly INavigator _navigator;
        private readonly ILiveTilesService _liveTiles;
        private readonly IDeviceOptionSettings _settings;
        private readonly ITreasureTagReminderStore _reminderIcons;
        private DeviceWizardViewModel _wizard;
        private string _address = string.Empty;
        private readonly TreasureTagReminderChoice _reminderChoice = new TreasureTagReminderChoice();

        public WizardPageViewModel(
            DeviceCatalogService catalog,
            INavigator navigator,
            ILiveTilesService liveTiles,
            IDeviceOptionSettings settings,
            ITreasureTagReminderStore reminderIcons)
        {
            _catalog = catalog;
            _navigator = navigator;
            _liveTiles = liveTiles;
            _settings = settings;
            _reminderIcons = reminderIcons;
            Busy = new WizardBusyCommand();
        }

        public DeviceWizardViewModel Wizard => _wizard;

        public WizardBusyCommand Busy { get; }

        public string Address => _address;

        public string AccentHex => _wizard == null ? "#0078D4" : _wizard.AccentHex;

        public AccessoryKind Kind => _wizard == null
            ? AccessoryKind.Unknown
            : NokiaAccessoryCatalog.Resolve(_wizard.Device).Kind;

        public TreasureTagReminderIconKind ReminderKind => _reminderChoice.Kind;

        public byte[] CustomReminderImage => _reminderChoice.CustomImageBytes;

        public async Task<bool> ActivateAsync(string address)
        {
            if (string.IsNullOrWhiteSpace(address))
            {
                _navigator.NavigateAndClear(RootShellNavigation.AfterLeavingWizard());
                return false;
            }

            _address = ConnectedDevice.NormalizeAddress(address);
            var device = await _catalog.FindAsync(_address)
                ?? ConnectedDevice.Create(_address, UiCopy.Get(UiStringKeys.DeviceUnknown), true);
            await _catalog.MarkSetupShownAsync(_address);
            _wizard = DeviceWizardCatalog.For(device);
            var localizedDefaultName = UiWizardCopy.DefaultName(_wizard);
            _wizard.DeviceName = localizedDefaultName;
            var storedName = _settings.Read(_address, "accessory-name", localizedDefaultName);
            if (!string.IsNullOrWhiteSpace(storedName))
            {
                _wizard.DeviceName = storedName;
            }

            var storedIcon = await _reminderIcons.LoadAsync(_address);
            if (storedIcon != null)
            {
                _reminderChoice.Load(storedIcon.Kind, storedIcon.CustomImageBytes);
            }
            else
            {
                _reminderChoice.Load(TreasureTagReminderIconKind.Default, null);
            }

            OnPropertyChanged(nameof(Wizard));
            OnPropertyChanged(nameof(AccentHex));
            OnPropertyChanged(nameof(Kind));
            OnPropertyChanged(nameof(ReminderKind));
            return true;
        }

        public void SetName(string name)
        {
            if (_wizard == null)
            {
                return;
            }

            _wizard.DeviceName = string.IsNullOrWhiteSpace(name) ? UiWizardCopy.DefaultName(_wizard) : name.Trim();
            OnPropertyChanged(nameof(Wizard));
        }

        public void BeginCustomIconPick()
        {
            _reminderChoice.BeginCustomPick();
            OnPropertyChanged(nameof(ReminderKind));
        }

        public void CancelCustomIconPick()
        {
            _reminderChoice.CancelCustomPick();
            OnPropertyChanged(nameof(ReminderKind));
        }

        public async Task SelectReminderIconAsync(TreasureTagReminderIconKind kind, byte[] customImage = null)
        {
            _reminderChoice.Select(kind, customImage);
            await PersistReminderIconAsync();
            OnPropertyChanged(nameof(ReminderKind));
        }

        public void GoBack()
        {
            _wizard?.GoBack();
            OnPropertyChanged(nameof(Wizard));
        }

        public bool GoNext()
        {
            if (_wizard == null)
            {
                return false;
            }

            _wizard.GoNext();
            OnPropertyChanged(nameof(Wizard));
            return _wizard.IsCompleted;
        }

        public async Task CompleteAsync()
        {
            if (_wizard == null)
            {
                return;
            }

            _settings.Save(_address, "accessory-name", _wizard.DeviceName);
            await PersistReminderIconAsync();
            await _catalog.SetOobeCompletedAsync(_address, true);
            var stored = await _catalog.LoadStoredDevicesAsync();
            var pinned = await _catalog.LoadPinnedAddressesAsync();
            await _liveTiles.RefreshAsync(stored, pinned);
        }

        public void Leave()
        {
            _navigator.NavigateAndClear(RootShellNavigation.AfterLeavingWizard());
        }

        public void OpenDeviceAfterComplete()
        {
            App.PendingLaunchArguments = "device=" + _address;
            _navigator.NavigateAndClear(RootShellNavigation.AfterLeavingWizard());
        }

        private async Task PersistReminderIconAsync()
        {
            if (string.IsNullOrWhiteSpace(_address) || !IsTreasureTagWizard())
            {
                return;
            }

            if (_reminderChoice.Kind == TreasureTagReminderIconKind.Custom
                && (_reminderChoice.CustomImageBytes == null || _reminderChoice.CustomImageBytes.Length == 0))
            {
                return;
            }

            var selection = new TreasureTagReminderSelection(
                _address,
                _reminderChoice.Kind,
                _reminderChoice.CustomImageBytes);
            await _reminderIcons.SaveAsync(selection);
            try
            {
                await TreasureTagReminderIconResolver.PersistCustomFileAsync(selection);
            }
            catch (Exception)
            {
            }
        }

        private bool IsTreasureTagWizard()
        {
            return Kind == AccessoryKind.TreasureTag
                || Kind == AccessoryKind.TreasureTagMini
                || Kind == AccessoryKind.Valora;
        }
    }
}
