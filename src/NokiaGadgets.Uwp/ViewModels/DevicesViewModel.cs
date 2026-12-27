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
            _dispatcher = Windows.UI.Xaml.Window.Current?.Dispatcher;
            Tiles = new ObservableCollection<DeviceTileViewModel>();
            StatusText = UiCopy.Get(UiStringKeys.ListingLoading);
            RefreshCommand = new RelayCommand(() => { _ = RefreshAsync(); });
            TurnOnBluetoothCommand = new RelayCommand(() => { _ = TurnOnBluetoothAsync(); });
            WinRtBluetoothRadioMonitor.Shared.Changed += OnBluetoothRadioChanged;
        }

        public void StartLiveUpdates()
        {
            _liveUpdatesActive = true;
            AccessoryLiveConnectionHub.Changed -= OnLiveConnectionChanged;
            AccessoryLiveConnectionHub.Changed += OnLiveConnectionChanged;
            AccessoryLiveConnectionHub.ListingChanged -= OnLiveListingChanged;
            AccessoryLiveConnectionHub.ListingChanged += OnLiveListingChanged;
        }

        public void StopLiveUpdates()
        {
            _liveUpdatesActive = false;
            AccessoryLiveConnectionHub.Changed -= OnLiveConnectionChanged;
            AccessoryLiveConnectionHub.ListingChanged -= OnLiveListingChanged;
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
            var next = query ?? string.Empty;
            if (string.Equals(_searchQuery, next, StringComparison.Ordinal))
            {
                return;
            }

            _searchQuery = next;
            RebuildTiles();
        }

        public async Task<bool> HasRemovedDevicesAsync()
        {
            var deleted = await Task.Run(() => _catalog.LoadDeletedDevicesAsync());
            return deleted.Any(device => device.IsDeleted);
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

        private const string CustomNameOptionId = "accessory-name";
        private const string AddDeviceKey = "";
        private static readonly TimeSpan LiveListingDelay = TimeSpan.FromMilliseconds(150);
        private readonly Windows.UI.Core.CoreDispatcher _dispatcher;
        private Dictionary<string, ListingSettings> _listingSettings =
            new Dictionary<string, ListingSettings>(StringComparer.OrdinalIgnoreCase);
        private int _listingVersion;
        private bool _locationRotationApplied;
        private bool _isApplyingLiveListing;
        private bool _liveListingPending;
        private Task _activeRefresh;
        private bool _refreshPending;
        private bool _liveUpdatesActive;
        private int _liveListingVersion;

        private async Task<IReadOnlyList<DeviceTile>> ApplyRefreshTilesAsync(IReadOnlyList<DeviceTile> tiles, int liveVersion)
        {
            while (true)
            {
                if (liveVersion != _liveListingVersion)
                {
                    // A live change arrived while this refresh was reading its snapshot.
                    liveVersion = _liveListingVersion;
                    tiles = await Task.Run(() => _catalog.LoadListingAsync());
                    continue;
                }

                await ApplyListingTilesAsync(tiles);
                if (liveVersion == _liveListingVersion)
                {
                    return tiles;
                }
            }
        }

        private async Task RefreshOnceAsync()
        {
            IsRefreshing = true;
            var paintedFromCache = _gridItems.Any(item => !item.IsAddDevice);
            Task initialHydration = Task.CompletedTask;
            try
            {
                var liveVersion = _liveListingVersion;
                var cachedTiles = await Task.Run(() => _catalog.LoadListingAsync());
                if (cachedTiles.Count > 0)
                {
                    cachedTiles = await ApplyRefreshTilesAsync(cachedTiles, liveVersion);
                    paintedFromCache = true;
                    StatusText = FormatConnectedStatus(cachedTiles);
                }
                else
                {
                    StatusText = UiCopy.Get(UiStringKeys.ListingLoading);
                }

                await YieldForRenderingAsync();
                initialHydration = HydrateListingChromeSafelyAsync();

                await Task.Run(() => WinRtBluetoothRadioMonitor.Shared.RefreshNowAsync());
                OnPropertyChanged(nameof(IsBluetoothOff));
                await _nfc.InitializeAsync();

                var bluetoothOn = WinRtBluetoothRadioMonitor.Shared.IsOn;
                var scanActive = true;
                var scanLiveVersion = _liveListingVersion;
                IReadOnlyList<DeviceTile> tiles;
                try
                {
                    tiles = bluetoothOn
                        ? await Task.Run(() => _catalog.RefreshAsync(async discovered =>
                        {
                            try
                            {
                                await RunOnUiAsync(async () =>
                                {
                                    if (scanActive)
                                    {
                                        var current = await ApplyRefreshTilesAsync(discovered, scanLiveVersion);
                                        paintedFromCache = true;
                                        StatusText = FormatConnectedStatus(current);
                                    }
                                }).ConfigureAwait(false);
                            }
                            catch (Exception exception)
                            {
                                RuntimeExceptionLog.Write("DevicesViewModel.DiscoveredDevices", exception);
                            }
                        }))
                        : await Task.Run(() => _catalog.MarkBluetoothDisconnectedAsync());
                }
                finally
                {
                    scanActive = false;
                }

                tiles = await ApplyRefreshTilesAsync(tiles, scanLiveVersion);
                paintedFromCache = true;
                StatusText = FormatConnectedStatus(tiles);
                await ShowWizardForNewDevicesAsync();
                await initialHydration;
                await HydrateListingChromeAsync();
                var stored = await Task.Run(() => _catalog.LoadStoredDevicesAsync());
                // Location permission must be requested from the UI thread.
                await _locations.RecordAsync(stored, DateTime.UtcNow);
                _lastLocations = await Task.Run(() => _locationStore.LoadAllAsync());
                RebuildTiles();
                var pinned = await Task.Run(() => _catalog.LoadPinnedAddressesAsync());
                await _liveTiles.RefreshAsync(stored, pinned);
                await Task.Run(() => _notifications.ObserveAsync(stored));
                await ClearLatchedChargerBlinksAsync(stored);
                StatusText = FormatConnectedStatus(tiles);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("DevicesViewModel.Refresh", exception);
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
                await initialHydration;
                IsRefreshing = false;
            }
        }

        private async Task YieldForRenderingAsync()
        {
            if (_dispatcher != null && _dispatcher.HasThreadAccess)
            {
                await _dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Low, () => { });
                return;
            }

            await Task.Yield();
        }

        private async Task RunOnUiAsync(Func<Task> action)
        {
            if (_dispatcher == null || _dispatcher.HasThreadAccess)
            {
                await action();
                return;
            }

            var completion = new TaskCompletionSource<bool>();
            await _dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Low, async () =>
            {
                try
                {
                    await action();
                    completion.TrySetResult(true);
                }
                catch (Exception exception)
                {
                    completion.TrySetException(exception);
                }
            });
            await completion.Task.ConfigureAwait(false);
        }

        private async Task ApplyListingTilesAsync(IReadOnlyList<DeviceTile> tiles)
        {
            var version = ++_listingVersion;
            var items = DeviceGridFactory.CreateFromTiles(tiles);
            var settings = await Task.Run(() => LoadListingSettings(items));
            if (version != _listingVersion)
            {
                return;
            }

            _gridItems.Clear();
            _gridItems.AddRange(items);
            _listingSettings = settings;
            RebuildTiles();
        }

        private Dictionary<string, ListingSettings> LoadListingSettings(IReadOnlyList<DeviceGridItem> items)
        {
            var addresses = items
                .Where(item => !item.IsAddDevice && !string.IsNullOrWhiteSpace(item.BluetoothAddress))
                .Select(item => item.BluetoothAddress)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
            var batch = _settings as IDeviceOptionSettingsBatch;
            IReadOnlyDictionary<string, string> names = null;
            IReadOnlyDictionary<string, string> mutes = null;
            if (batch != null)
            {
                names = batch.ReadMany(addresses, CustomNameOptionId, string.Empty);
                mutes = batch.ReadMany(addresses, DeviceNotificationCatalog.MuteOptionId, "0");
            }

            var result = new Dictionary<string, ListingSettings>(StringComparer.OrdinalIgnoreCase);
            foreach (var address in addresses)
            {
                var name = names != null
                    ? names[address]
                    : _settings.Read(address, CustomNameOptionId, string.Empty);
                var mute = mutes != null
                    ? mutes[address]
                    : _settings.Read(address, DeviceNotificationCatalog.MuteOptionId, "0");
                result[address] = new ListingSettings
                {
                    CustomName = string.IsNullOrWhiteSpace(name) ? null : name,
                    IsMuted = TreasureTagMuteChrome.IsMuted(mute)
                };
            }

            return result;
        }

        private async Task HydrateListingChromeAsync()
        {
            var snapshot = _gridItems.ToArray();
            var locations = await Task.Run(() => _locationStore.LoadAllAsync());
            var visuals = await TreasureTagReminderIconResolver.ResolveAllAsync(snapshot, _reminderIcons);
            _lastLocations = locations;
            _reminderVisuals = visuals;
            RebuildTiles();
        }

        private async Task HydrateListingChromeSafelyAsync()
        {
            try
            {
                await HydrateListingChromeAsync();
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("DevicesViewModel.HydrateListingChrome", exception);
            }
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
            var previewEnabled = !_usesList && WinRtTileLocationPreviewSettings.IsEnabled();
            if (!previewEnabled && !_locationRotationApplied)
            {
                return;
            }

            _locationRotationApplied = previewEnabled;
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
                await ApplyListingTilesAsync(await Task.Run(() => _catalog.LoadListingAsync()));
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
                if (!AutoWizardPolicy.ShouldLaunchRestored(
                        true,
                        device,
                        await _catalog.IsOobeCompletedAsync(address),
                        await _catalog.IsHiddenAsync(address)))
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
            var existing = new Dictionary<string, DeviceTileViewModel>(StringComparer.OrdinalIgnoreCase);
            foreach (var tile in Tiles)
            {
                existing[TileKey(tile)] = tile;
            }

            var desired = new List<DeviceTileViewModel>(_gridItems.Count);
            foreach (var entry in _gridItems)
            {
                TreasureTagReminderVisual visual = null;
                ListingSettings settings = null;
                if (!string.IsNullOrWhiteSpace(entry.BluetoothAddress))
                {
                    _reminderVisuals.TryGetValue(entry.BluetoothAddress, out visual);
                    _listingSettings.TryGetValue(entry.BluetoothAddress, out settings);
                }

                var customName = settings?.CustomName;
                var location = ReadLastLocation(entry.BluetoothAddress);
                var reminderKind = visual == null ? TreasureTagReminderIconKind.Default : visual.Kind;
                var overlay = visual == null ? null : visual.OverlayUri;
                var isMuted = !entry.IsAddDevice && settings != null && settings.IsMuted;
                var key = entry.IsAddDevice ? AddDeviceKey : entry.BluetoothAddress;
                DeviceTileViewModel tile;
                if (!existing.TryGetValue(key, out tile)
                    || !tile.MatchesInput(entry, customName, _usesList, location, reminderKind, overlay, isMuted))
                {
                    tile = new DeviceTileViewModel(
                        entry,
                        customName,
                        _usesList,
                        _listWidth,
                        location,
                        reminderKind,
                        overlay,
                        isMuted);
                }

                if (query.Length > 0
                    && !entry.IsAddDevice
                    && tile.DisplayName.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0
                    && tile.HardwareName.IndexOf(query, StringComparison.OrdinalIgnoreCase) < 0)
                {
                    continue;
                }

                desired.Add(tile);
            }

            ListingCollectionReconciler.Reconcile(
                Tiles,
                desired,
                TileKey,
                (current, updated) =>
                {
                    if (!ReferenceEquals(current, updated))
                    {
                        current.UpdateFrom(updated);
                    }
                });
            ApplyLocationRotation();
        }

        private static string TileKey(DeviceTileViewModel tile)
        {
            return tile.IsAddDevice ? AddDeviceKey : tile.BluetoothAddress;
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

        private void OnLiveConnectionChanged(object sender, ConnectedDevice device)
        {
            OnLiveListingChanged(sender, EventArgs.Empty);
        }

        private async void OnLiveListingChanged(object sender, EventArgs e)
        {
            try
            {
                var dispatcher = _dispatcher
                    ?? Windows.ApplicationModel.Core.CoreApplication.MainView.CoreWindow?.Dispatcher;
                if (dispatcher != null && !dispatcher.HasThreadAccess)
                {
                    await dispatcher.RunAsync(
                        Windows.UI.Core.CoreDispatcherPriority.Normal,
                        () => { _ = ApplyLiveListingAsync(); });
                    return;
                }

                await ApplyLiveListingAsync();
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("DevicesViewModel.LiveListing", exception);
            }
        }

        public async Task ApplyLiveListingAsync()
        {
            _liveListingVersion++;
            if (_isApplyingLiveListing)
            {
                _liveListingPending = true;
                return;
            }

            _isApplyingLiveListing = true;
            try
            {
                do
                {
                    do
                    {
                        _liveListingPending = false;
                        await Task.Delay(LiveListingDelay);
                        if (!_liveUpdatesActive)
                        {
                            return;
                        }

                        var tiles = await Task.Run(() => _catalog.LoadListingAsync());
                        if (!_liveUpdatesActive)
                        {
                            return;
                        }

                        await ApplyListingTilesAsync(tiles);
                        StatusText = FormatConnectedStatus(tiles);
                    }
                    while (_liveListingPending);

                    try
                    {
                        await ShowPendingSetupAsync();
                    }
                    catch (Exception exception)
                    {
                        RuntimeExceptionLog.Write("DevicesViewModel.PendingSetup", exception);
                    }

                    if (_liveUpdatesActive)
                    {
                        await HydrateListingChromeAsync();
                    }
                }
                while (_liveListingPending && _liveUpdatesActive);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("DevicesViewModel.LiveListing", exception);
            }
            finally
            {
                _isApplyingLiveListing = false;
                _liveListingPending = false;
            }
        }

        private sealed class ListingSettings
        {
            public string CustomName { get; set; }
            public bool IsMuted { get; set; }
        }

    }
}
