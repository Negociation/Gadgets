using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using System.Windows.Input;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class AddDeviceViewModel : Observable
    {
        private readonly IUnpairedAccessoryScanner _scanner;
        private readonly IBluetoothPairingService _pairing;
        private readonly INavigator _navigator;
        private readonly IDialogService _dialogs;
        private readonly DeviceCatalogService _catalog;
        private string _statusText;
        private bool _isBusy;

        public AddDeviceViewModel(
            IUnpairedAccessoryScanner scanner,
            IBluetoothPairingService pairing,
            INavigator navigator,
            IDialogService dialogs,
            DeviceCatalogService catalog)
        {
            _catalog = catalog;
            _scanner = scanner;
            _pairing = pairing;
            _navigator = navigator;
            _dialogs = dialogs;
            Devices = new ObservableCollection<UnpairedAccessoryViewModel>();
            StatusText = UiCopy.Get(UiStringKeys.AddDeviceScanning);
            RefreshCommand = new RelayCommand(() => { _ = ScanAsync(); });
            OpenWindowsSettingsCommand = new RelayCommand(() => { _ = WindowsBluetoothSettingsLauncher.OpenAsync(); });
        }

        public ObservableCollection<UnpairedAccessoryViewModel> Devices { get; }

        public ICommand RefreshCommand { get; }

        public ICommand OpenWindowsSettingsCommand { get; }

        public string Title => UiCopy.Get(UiStringKeys.AddDeviceTitle);

        public string RefreshTitle => UiCopy.Get(UiStringKeys.AddDeviceRefresh);

        public string WindowsSettingsTitle => UiCopy.Get(UiStringKeys.AddDeviceWindowsSettings);

        public string StatusText
        {
            get => _statusText;
            private set => Set(ref _statusText, value);
        }

        public bool IsBusy
        {
            get => _isBusy;
            private set => Set(ref _isBusy, value);
        }

        public async Task ScanAsync()
        {
            if (IsBusy)
            {
                return;
            }

            IsBusy = true;
            StatusText = UiCopy.Get(UiStringKeys.AddDeviceScanning);
            Devices.Clear();
            try
            {
                var nearby = await _scanner.FindNearbyAsync();
                foreach (var accessory in nearby)
                {
                    Devices.Add(new UnpairedAccessoryViewModel(accessory));
                }

                StatusText = Devices.Count == 0
                    ? UiCopy.Get(UiStringKeys.AddDeviceEmpty)
                    : string.Empty;
            }
            catch (Exception exception)
            {
                StatusText = exception.Message;
            }
            finally
            {
                IsBusy = false;
            }
        }

        public async Task PairAsync(UnpairedAccessoryViewModel item)
        {
            if (item == null || IsBusy)
            {
                return;
            }

            IsBusy = true;
            StatusText = UiCopy.Get(UiStringKeys.AddDevicePairing);
            try
            {
                var paired = await _pairing.PairAsync(item.Accessory);
                if (paired)
                {
                    var accessory = item.Accessory;
                    await _catalog.AddManuallyAsync(NokiaGadgets.Domain.ConnectedDevice.Create(
                        accessory.BluetoothAddress,
                        accessory.Name,
                        isConnected: false,
                        audioLink: accessory.IsBluetoothAudio
                            ? NokiaGadgets.Domain.AudioLink.Bluetooth
                            : NokiaGadgets.Domain.AudioLink.None,
                        hasMicrophone: accessory.IsBluetoothAudio));
                    _navigator.GoBackInShell();
                    return;
                }

                await ShowPairingFailureAsync(item.Accessory);
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("AddDeviceViewModel.Pair", exception);
                await ShowPairingFailureAsync(item.Accessory);
            }
            finally
            {
                IsBusy = false;
                if (string.Equals(StatusText, UiCopy.Get(UiStringKeys.AddDevicePairing), StringComparison.Ordinal))
                {
                    StatusText = string.Empty;
                }
            }
        }

        private async Task ShowPairingFailureAsync(UnpairedAccessory accessory)
        {
            if (PairingErrorTutorial.UsesResetTutorial(accessory.Kind))
            {
                _navigator.NavigateInShell(
                    NavigationDestination.PairingError,
                    new PairingErrorLaunch(accessory.Kind, accessory.Name));
                return;
            }

            await _dialogs.ShowMessageAsync(
                UiCopy.Get(UiStringKeys.PairingTryAgainTitle),
                UiCopy.Get(UiStringKeys.PairingFailed),
                UiCopy.Get(UiStringKeys.PairingErrorOk));
        }
    }
}
