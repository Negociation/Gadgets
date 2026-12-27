using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Input;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class DevicesViewModel : Observable
    {
        private readonly DeviceCatalogService _catalog;
        private readonly INavigator _navigator;
        private readonly IBluetoothConnectionController _connections;
        private readonly ILiveTilesService _liveTiles;
        private readonly IAccessoryNotificationService _notifications;
        private readonly INfcAccessoryService _nfc;
        private readonly IDeviceOptionSettings _settings;
        private readonly ChargerBlinkWriter _blink;
        private readonly LastKnownLocationRecorder _locations;
        private readonly ILastKnownLocationStore _locationStore;
        private readonly ITreasureTagReminderStore _reminderIcons;
        private readonly IDialogService _dialogs;
        private readonly List<DeviceGridItem> _gridItems = new List<DeviceGridItem>();
        private IReadOnlyDictionary<string, TreasureTagReminderVisual> _reminderVisuals =
            new Dictionary<string, TreasureTagReminderVisual>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _knownAddresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private IReadOnlyDictionary<string, LastKnownLocation> _lastLocations =
            new Dictionary<string, LastKnownLocation>(StringComparer.OrdinalIgnoreCase);
        private DateTime _rotationStartedAtUtc = DateTime.UtcNow;
        private bool _hasLoadedDevices;
        private bool _isRefreshing;
        private bool _usesList;
        private double _listWidth;
        private string _searchQuery = string.Empty;
        private string _statusText;

        public DevicesViewModel(
            DeviceCatalogService catalog,
            INavigator navigator,
            IBluetoothConnectionController connections,
            ILiveTilesService liveTiles,
            IAccessoryNotificationService notifications,
            INfcAccessoryService nfc,
            IDeviceOptionSettings settings,
            ChargerBlinkWriter blink,
            LastKnownLocationRecorder locations,
            ILastKnownLocationStore locationStore,
            ITreasureTagReminderStore reminderIcons,
            IDialogService dialogs)
        {
            _catalog = catalog;
            _navigator = navigator;
            _connections = connections;
            _liveTiles = liveTiles;
            _notifications = notifications;
            _nfc = nfc;
            _settings = settings;
            _blink = blink;
            _locations = locations;
            _locationStore = locationStore;
            _reminderIcons = reminderIcons;
            _dialogs = dialogs;
            Tiles = new ObservableCollection<DeviceTileViewModel>();
            StatusText = UiCopy.Get(UiStringKeys.ListingLoading);
            RefreshCommand = new RelayCommand(() => { _ = RefreshAsync(); });
            TurnOnBluetoothCommand = new RelayCommand(() => { _ = TurnOnBluetoothAsync(); });
            WinRtBluetoothRadioMonitor.Shared.Changed += OnBluetoothRadioChanged;
        }

        public void StartLiveUpdates()
        {
            AccessoryLiveConnectionHub.Changed -= OnLiveConnectionChanged;
            AccessoryLiveConnectionHub.Changed += OnLiveConnectionChanged;
        }

        public void StopLiveUpdates()
        {
            AccessoryLiveConnectionHub.Changed -= OnLiveConnectionChanged;
        }

        public ObservableCollection<DeviceTileViewModel> Tiles { get; }

        public ICommand RefreshCommand { get; }

        public ICommand TurnOnBluetoothCommand { get; }

        public bool IsBluetoothOff => !WinRtBluetoothRadioMonitor.Shared.IsOn;

        public string BluetoothOffTitle => UiCopy.Get(UiStringKeys.BluetoothOffTitle);

        public string BluetoothOffMessage => UiCopy.Get(UiStringKeys.BluetoothOffMessage);

        public string BluetoothTurnOnTitle => UiCopy.Get(UiStringKeys.BluetoothTurnOn);

        public string HeaderTitle => UiCopy.Get(UiStringKeys.ListingHeroTitle);

        public string HeaderDescription => UiCopy.Get(UiStringKeys.ListingHeroDescription);

        public string SectionTitle => UiCopy.Get(UiStringKeys.ListingSectionTitle);

        public string RefreshTitle => UiCopy.Get(UiStringKeys.ListingRefresh);

        public string StatusText
        {
            get => _statusText;
            private set => Set(ref _statusText, value);
        }

        public bool IsRefreshing
        {
            get => _isRefreshing;
            private set => Set(ref _isRefreshing, value);
        }

        public void ApplyListing(bool usesList, double listWidth)
        {
            if (usesList != _usesList || (usesList && Math.Abs(listWidth - _listWidth) > 0.5))
            {
                _usesList = usesList;
                _listWidth = listWidth;
                RebuildTiles();
                return;
            }

            _usesList = usesList;
            _listWidth = listWidth;
            ApplyLocationRotation();
        }

        public void ApplySearch(string query)
        {
            _searchQuery = query ?? string.Empty;
            RebuildTiles();
        }

        public Task RefreshAsync()
        {
            if (_activeRefresh != null && !_activeRefresh.IsCompleted)
            {
                _refreshPending = true;
                return _activeRefresh;
            }

            _activeRefresh = RefreshLoopAsync();
            return _activeRefresh;
        }

        private async Task RefreshLoopAsync()
        {
            do
            {
                _refreshPending = false;
                await RefreshOnceAsync();
            }
            while (_refreshPending);
        }

        private Task _activeRefresh;
        private bool _refreshPending;

        private async Task RefreshOnceAsync()
        {
            IsRefreshing = true;
            await WinRtBluetoothRadioMonitor.Shared.RefreshNowAsync();
            OnPropertyChanged(nameof(IsBluetoothOff));
            var paintedFromCache = false;
            try
            {
                var cachedTiles = await _catalog.LoadListingAsync();
                if (cachedTiles.Count > 0)
                {
                    ApplyListingTiles(cachedTiles);
                    paintedFromCache = true;
                    await HydrateListingChromeAsync();
                    StatusText = FormatConnectedStatus(cachedTiles);
                }
                else
                {
                    StatusText = UiCopy.Get(UiStringKeys.ListingLoading);
                }

                await _nfc.InitializeAsync();
                var tiles = WinRtBluetoothRadioMonitor.Shared.IsOn
                    ? await _catalog.RefreshAsync()
                    : await _catalog.MarkBluetoothDisconnectedAsync();
                ApplyListingTiles(tiles);
                await HydrateListingChromeAsync();
                await ShowWizardForNewDevicesAsync();
                var stored = await _catalog.LoadStoredDevicesAsync();
                await _locations.RecordAsync(stored, DateTime.UtcNow);
                _lastLocations = await _locationStore.LoadAllAsync();
                RebuildTiles();
                var pinned = await _catalog.LoadPinnedAddressesAsync();
                await _liveTiles.RefreshAsync(stored, pinned);
                await _notifications.ObserveAsync(stored);
                await ClearLatchedChargerBlinksAsync(stored);
                StatusText = FormatConnectedStatus(tiles);
            }
            catch (Exception exception)
            {
                if (!paintedFromCache)
                {
                    _gridItems.Clear();
                    _gridItems.AddRange(DeviceGridFactory.Create(Array.Empty<ConnectedDevice>()));
                    RebuildTiles();
                }

                StatusText = UiCopy.Format(UiStringKeys.ListingBluetoothFailed, exception.Message);
            }
            finally
            {
                IsRefreshing = false;
            }
        }

        private void ApplyListingTiles(IReadOnlyList<DeviceTile> tiles)
        {
            _gridItems.Clear();
            _gridItems.AddRange(DeviceGridFactory.CreateFromTiles(tiles));
            RebuildTiles();
        }

        private async Task HydrateListingChromeAsync()
        {
            _lastLocations = await _locationStore.LoadAllAsync();
            _reminderVisuals = await TreasureTagReminderIconResolver.ResolveAllAsync(_gridItems, _reminderIcons);
            RebuildTiles();
        }

        private static string FormatConnectedStatus(IReadOnlyList<DeviceTile> tiles)
        {
            var connectedCount = tiles.Count(tile => tile.IsConnected);
            return connectedCount == 1
                ? UiCopy.Get(UiStringKeys.ListingConnectedOne)
                : UiCopy.Format(UiStringKeys.ListingConnectedMany, connectedCount);
        }

        public void ApplyLocationRotation()
        {
            var elapsed = (DateTime.UtcNow - _rotationStartedAtUtc).TotalSeconds;
            var previewEnabled = WinRtTileLocationPreviewSettings.IsEnabled();
            foreach (var tile in Tiles)
            {
                tile.ApplyLocationRotation(elapsed, _usesList, previewEnabled);
            }
        }

        public Task OpenTileAsync(DeviceTileViewModel tile)
        {
            if (tile == null)
            {
                return Task.CompletedTask;
            }

            if (tile.IsAddDevice)
            {
                if (AddDeviceLaunch.OpensWindowsBluetoothSettings(DevicePlatform.IsDesktop))
                {
                    return WindowsBluetoothSettingsLauncher.OpenAsync();
                }

                _navigator.NavigateInShell(NavigationDestination.AddDevice);
                return Task.CompletedTask;
            }

            _navigator.NavigateInShell(NavigationDestination.Device, DevicePageViewModelFactory.CreateFromTile(tile));
            return Task.CompletedTask;
        }

        public async Task<bool> IsPinnedAsync(string bluetoothAddress)
        {
            return await _catalog.IsPinnedAsync(bluetoothAddress);
        }

        public async Task TogglePinAsync(DeviceTileViewModel tile)
        {
            try
            {
                var device = await _catalog.FindAsync(tile.BluetoothAddress)
                    ?? ConnectedDevice.Create(tile.BluetoothAddress, tile.HardwareName, tile.IsConnected);
                var pinned = await _catalog.IsPinnedAsync(tile.BluetoothAddress);
                if (pinned)
                {
                    await _liveTiles.UnpinAsync(tile.BluetoothAddress);
                    await _catalog.SetPinnedAsync(tile.BluetoothAddress, false);
                    StatusText = UiCopy.Format(UiStringKeys.ListingUnpinnedStatus, tile.DisplayName);
                    return;
                }

                var created = await _liveTiles.PinAsync(device);
                if (!created)
                {
                    StatusText = UiCopy.Get(UiStringKeys.ListingTileNotPinned);
                    return;
                }

                await _catalog.SetPinnedAsync(tile.BluetoothAddress, true);
                StatusText = UiCopy.Format(UiStringKeys.ListingPinnedStatus, tile.DisplayName);
            }
            catch (Exception exception)
            {
                StatusText = UiCopy.Format(UiStringKeys.ListingTileFailed, exception.Message);
            }
        }

        public async Task ConnectAsync(DeviceTileViewModel tile)
        {
            try
            {
                if (!await BluetoothOffPrompt.AllowConnectAsync(_dialogs))
                {
                    return;
                }

                await _connections.ConnectAsync(tile.BluetoothAddress);
                await RefreshAsync();
            }
            catch (Exception exception)
            {
                StatusText = UiCopy.Format(UiStringKeys.ListingConnectFailed, exception.Message);
            }
        }

        public async Task DisconnectAsync(DeviceTileViewModel tile)
        {
            try
            {
                await _connections.DisconnectAsync(tile.BluetoothAddress);
                await RefreshAsync();
            }
            catch (Exception exception)
            {
                StatusText = UiCopy.Format(UiStringKeys.ListingDisconnectFailed, exception.Message);
            }
        }

        public void OpenWizard(DeviceTileViewModel tile)
        {
            _navigator.NavigateAndClear(NavigationDestination.Wizard, tile.BluetoothAddress);
        }

        private readonly HashSet<string> _removingAddresses =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public async Task RemoveAsync(DeviceTileViewModel tile)
        {
            if (tile == null || !_removingAddresses.Add(tile.BluetoothAddress))
            {
                return;
            }

            try
            {
                var wasPinned = await _catalog.IsPinnedAsync(tile.BluetoothAddress);
                var disconnectError = await DeviceRemoval.RemoveAsync(
                    _catalog,
                    tile.BluetoothAddress,
                    _connections.DisconnectRemovedDeviceAsync);
                _knownAddresses.Remove(tile.BluetoothAddress);
                ApplyListingTiles(await _catalog.LoadListingAsync());
                if (wasPinned)
                {
                    try
                    {
                        await _liveTiles.UnpinAsync(tile.BluetoothAddress);
                    }
                    catch (Exception exception)
                    {
                        RuntimeExceptionLog.Write("DevicesViewModel.Remove.Unpin", exception);
                    }
                }

                await RefreshAsync();
                if (disconnectError != null)
                {
                    RuntimeExceptionLog.Write("DevicesViewModel.Remove.Disconnect", disconnectError);
                    var message = UiCopy.Format(UiStringKeys.ListingRemoveDisconnectFailed, disconnectError.Message);
                    StatusText = message;
                    await _dialogs.ShowMessageAsync(
                        UiCopy.Get(UiStringKeys.ListingRemoveTitle),
                        message,
                        UiCopy.Get(UiStringKeys.ListingDetailsClose));
                }
            }
            finally
            {
                _removingAddresses.Remove(tile.BluetoothAddress);
            }
        }

        private async Task<bool> ShowPendingSetupAsync()
        {
            var pending = await _catalog.LoadPendingSetupAsync();
            if (pending.Count == 0 || !WinRtAutoWizardSettings.IsEnabled())
            {
                return false;
            }

            var root = Windows.UI.Xaml.Window.Current?.Content as Windows.UI.Xaml.Controls.Frame;
            if (root?.Content is NokiaGadgets.Uwp.Views.PreWizardPage
                || root?.Content is NokiaGadgets.Uwp.Views.DeviceWizardPage)
            {
                return true;
            }

            foreach (var address in pending)
            {
                var device = await _catalog.FindAsync(address);
                if (device == null || !device.IsConnected)
                {
                    continue;
                }

                _knownAddresses.Add(address);
                var profile = NokiaAccessoryCatalog.Resolve(device);
                if (!AutoWizardPolicy.ShouldLaunch(
                        true,
                        device.IsConnected,
                        await _catalog.IsOobeCompletedAsync(address),
                        await _catalog.IsHiddenAsync(address),
                        device.Name,
                        device.AudioLink == AudioLink.Bluetooth
                            || profile.Kind == AccessoryKind.GenericAudioBluetooth))
                {
                    await _catalog.MarkSetupShownAsync(address);
                    continue;
                }

                _navigator.NavigateAndClear(NavigationDestination.PreWizard, address);
                return true;
            }

            return false;
        }

        private async Task ShowWizardForNewDevicesAsync()
        {
            var openedPending = await ShowPendingSetupAsync();
            var connected = _gridItems.Where(item => !item.IsAddDevice && item.IsConnected).ToList();
            if (openedPending)
            {
                if (!_hasLoadedDevices)
                {
                    foreach (var item in connected)
                    {
                        _knownAddresses.Add(item.BluetoothAddress);
                    }
                }

                _hasLoadedDevices = true;
                return;
            }

            if (!_hasLoadedDevices)
            {
                foreach (var item in connected)
                {
                    _knownAddresses.Add(item.BluetoothAddress);
                }

                _hasLoadedDevices = true;
                return;
            }

            foreach (var item in connected)
            {
                if (_knownAddresses.Contains(item.BluetoothAddress))
                {
                    continue;
                }

                _knownAddresses.Add(item.BluetoothAddress);
                if (NokiaNfcUriParser.IsNfcDeviceId(item.BluetoothAddress)
                    || await _catalog.IsOobeCompletedAsync(item.BluetoothAddress)
                    || !WinRtAutoWizardSettings.IsEnabled()
                    || GenericAudioDiscovery.IsWiredIdentity(item.BluetoothAddress)
                    || !AutoWizardPolicy.IsCompatible(
                        item.HardwareName,
                        item.Kind == AccessoryKind.GenericAudioBluetooth))
                {
                    continue;
                }

                _navigator.NavigateAndClear(NavigationDestination.PreWizard, item.BluetoothAddress);
                return;
            }
        }

        private async Task ClearLatchedChargerBlinksAsync(IReadOnlyList<ConnectedDevice> stored)
        {
            foreach (var device in stored)
            {
                var profile = NokiaAccessoryCatalog.Resolve(device);
                if (profile.Kind != AccessoryKind.WirelessCharger)
                {
                    continue;
                }

                if (!WinRtNotificationBlinkState.ShouldClearLatchedBlink())
                {
                    continue;
                }

                try
                {
                    await _blink.ClearAsync(device.BluetoothAddress);
                }
                catch (Exception)
                {
                }
            }
        }

        private void RebuildTiles()
        {
            var query = (_searchQuery ?? string.Empty).Trim();
            Tiles.Clear();
            foreach (var entry in _gridItems)
            {
                TreasureTagReminderVisual visual = null;
                if (!string.IsNullOrWhiteSpace(entry.BluetoothAddress))
                {
                    _reminderVisuals.TryGetValue(entry.BluetoothAddress, out visual);
                }

                var tile = new DeviceTileViewModel(
                    entry,
                    ReadCustomName(entry.BluetoothAddress),
                    _usesList,
                    _listWidth,
                    ReadLastLocation(entry.BluetoothAddress),
                    visual == null ? TreasureTagReminderIconKind.Default : visual.Kind,
                    visual == null ? null : visual.OverlayUri,
                    !entry.IsAddDevice && TreasureTagMuteChrome.IsMuted(_settings.Read(entry.BluetoothAddress, DeviceNotificationCatalog.MuteOptionId, "0")));
                if (query.Length > 0
                    && !entry.IsAddDevice
                    && tile.DisplayName.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && tile.HardwareName.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                Tiles.Add(tile);
            }

            ApplyLocationRotation();
        }

        private string ReadLastLocation(string bluetoothAddress)
        {
            if (string.IsNullOrWhiteSpace(bluetoothAddress))
            {
                return string.Empty;
            }

            LastKnownLocation location;
            return _lastLocations.TryGetValue(bluetoothAddress, out location)
                ? location.PlaceName
                : string.Empty;
        }

        private string ReadCustomName(string bluetoothAddress)
        {
            if (string.IsNullOrWhiteSpace(bluetoothAddress))
            {
                return null;
            }

            var stored = _settings.Read(bluetoothAddress, "accessory-name", string.Empty);
            return string.IsNullOrWhiteSpace(stored) ? null : stored;
        }

        public async Task TurnOnBluetoothAsync()
        {
            await BluetoothOffPrompt.TurnOnOrOpenSettingsAsync();
            await ApplyBluetoothRadioChangeAsync();
        }

        private async void OnBluetoothRadioChanged(object sender, EventArgs e)
        {
            var dispatcher = Windows.ApplicationModel.Core.CoreApplication.MainView.CoreWindow == null
                ? null
                : Windows.ApplicationModel.Core.CoreApplication.MainView.CoreWindow.Dispatcher;
            if (dispatcher != null && !dispatcher.HasThreadAccess)
            {
                await dispatcher.RunAsync(
                    Windows.UI.Core.CoreDispatcherPriority.Normal,
                    () => { _ = ApplyBluetoothRadioChangeAsync(); });
                return;
            }

            await ApplyBluetoothRadioChangeAsync();
        }

        private async Task ApplyBluetoothRadioChangeAsync()
        {
            OnPropertyChanged(nameof(IsBluetoothOff));
            await RefreshAsync();
        }

        private async void OnLiveConnectionChanged(object sender, ConnectedDevice device)
        {
            var dispatcher = Windows.ApplicationModel.Core.CoreApplication.MainView.CoreWindow == null
                ? null
                : Windows.ApplicationModel.Core.CoreApplication.MainView.CoreWindow.Dispatcher;
            if (dispatcher != null && !dispatcher.HasThreadAccess)
            {
                await dispatcher.RunAsync(
                    Windows.UI.Core.CoreDispatcherPriority.Normal,
                    () => { _ = ApplyLiveListingAsync(); });
                return;
            }

            await ApplyLiveListingAsync();
        }

        public async Task ApplyLiveListingAsync()
        {
            var tiles = await _catalog.LoadListingAsync();
            ApplyListingTiles(tiles);
            await HydrateListingChromeAsync();
            StatusText = FormatConnectedStatus(tiles);
            try
            {
                await ShowPendingSetupAsync();
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("DevicesViewModel.PendingSetup", exception);
            }
        }
    }
}
