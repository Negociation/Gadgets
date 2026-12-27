using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class RestoredDeviceWizardTests : IDisposable
{
    private const string Address = "11:22:33:44:55:66";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-restored-wizard-" + Guid.NewGuid().ToString("N"));
    private readonly Scanner _scanner = new();
    private readonly SqliteDeviceStore _store;
    private readonly DeviceCatalogService _catalog;

    public RestoredDeviceWizardTests()
    {
        Batteries_V2.Init();
        Directory.CreateDirectory(_folder);
        _store = new SqliteDeviceStore(Path.Combine(_folder, "devices.db"), _ => { });
        _catalog = new DeviceCatalogService(_scanner, _store);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Reconnecting_removed_generic_audio_preserves_audio_and_requests_setup(bool throughEvent)
    {
        var connected = ConnectedDevice.Create(Address, "Random Speaker", true,
            audioLink: AudioLink.Bluetooth, hasMicrophone: true);
        _scanner.Devices = new[] { connected };
        await _catalog.RefreshAsync();
        await _catalog.SetOobeCompletedAsync(Address, true);
        await _catalog.HideAsync(Address);
        await _catalog.ObserveDeletedDeviceAsync(ConnectedDevice.Create(Address, "Random Speaker", false));

        var setup = new List<string>();
        if (throughEvent)
        {
            var coordinator = new AccessoryChangeCoordinator(
                _catalog,
                new AccessoryNotificationService(new Snapshots(), new Settings(), new Toasts()),
                new FileAccessoryNotificationLock(Path.Combine(_folder, "lock")),
                new AccessoryChangeCoordinatorOptions
                {
                    AutoWizardEnabled = () => true,
                    SetupRequired = device =>
                    {
                        setup.Add(device.BluetoothAddress);
                        return Task.CompletedTask;
                    }
                });
            await coordinator.DispatchAsync(
                new AccessoryChangeNotice(Address, "Random Speaker", true, null),
                AccessoryChangeSources.Foreground);
            Assert.Equal(new[] { Address }, setup);
        }
        else
        {
            _scanner.Devices = new[] { ConnectedDevice.Create(Address, "Random Speaker", true) };
            await _catalog.RefreshAsync();
        }

        var restored = await _catalog.FindAsync(Address);
        Assert.NotNull(restored);
        Assert.Equal(AudioLink.Bluetooth, restored!.AudioLink);
        Assert.True(restored.HasMicrophone);
        Assert.False(await _catalog.IsOobeCompletedAsync(Address));
        Assert.Contains(Address, await _catalog.LoadPendingSetupAsync());
        Assert.True(AutoWizardPolicy.ShouldLaunchRestored(true, restored, false, false));
    }

    [Fact]
    public void Restored_generic_bluetooth_device_opens_setup_when_connected()
    {
        var device = ConnectedDevice.Create(Address, "Unknown accessory", true);

        Assert.True(AutoWizardPolicy.ShouldLaunchRestored(true, device, false, false));
        Assert.False(AutoWizardPolicy.ShouldLaunchRestored(false, device, false, false));
        Assert.False(AutoWizardPolicy.ShouldLaunchRestored(true, device.WithConnection(false), false, false));
        Assert.False(AutoWizardPolicy.ShouldLaunchRestored(true, device, true, false));
        Assert.False(AutoWizardPolicy.ShouldLaunchRestored(true, device, false, true));
        Assert.False(AutoWizardPolicy.ShouldLaunchRestored(
            true, ConnectedDevice.Create("NFC:1234", "Tag", true), false, false));
    }

    [Fact]
    public void Listing_opens_pending_setup_before_loading_additional_listing_data()
    {
        var root = new DirectoryInfo(AppContext.BaseDirectory);
        while (root != null && !File.Exists(Path.Combine(root.FullName, "AGENTS.md")))
        {
            root = root.Parent;
        }

        Assert.NotNull(root);
        var code = File.ReadAllText(Path.Combine(root!.FullName, "src", "NokiaGadgets.Uwp", "ViewModels", "DevicesViewModel.cs"));
        var start = code.IndexOf("private async Task RefreshOnceAsync()", StringComparison.Ordinal);
        var end = code.IndexOf("private async Task ApplyListingTilesAsync", start, StringComparison.Ordinal);
        var refresh = code.Substring(start, end - start);
        var finalListing = refresh.IndexOf("await ApplyRefreshTilesAsync(tiles, scanLiveVersion);", StringComparison.Ordinal);
        var helperStart = code.IndexOf("private async Task<IReadOnlyList<DeviceTile>> ApplyRefreshTilesAsync", StringComparison.Ordinal);
        Assert.True(helperStart >= 0 && helperStart < start);
        Assert.Contains("await ApplyListingTilesAsync(tiles);", code.Substring(helperStart, start - helperStart));
        var wizard = refresh.IndexOf("await ShowWizardForNewDevicesAsync();", StringComparison.Ordinal);
        var hydration = refresh.IndexOf("await initialHydration;", StringComparison.Ordinal);

        Assert.True(finalListing >= 0 && wizard > finalListing);
        Assert.True(hydration > wizard);
        Assert.Contains("AutoWizardPolicy.ShouldLaunchRestored", code);
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private sealed class Scanner : IBluetoothScanner
    {
        public IReadOnlyList<ConnectedDevice> Devices { get; set; } = Array.Empty<ConnectedDevice>();
        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync() => Task.FromResult(Devices);
    }

    private sealed class Snapshots : IAccessorySnapshotStore
    {
        private AccessoryMonitorState _state = AccessoryMonitorState.Empty;
        public AccessoryMonitorState Load() => _state;
        public void Save(AccessoryMonitorState state) => _state = state;
    }

    private sealed class Settings : IDeviceNotificationSettings
    {
        public string Read(string bluetoothAddress, string optionId, string defaultValue) => defaultValue;
        public void Save(string bluetoothAddress, string optionId, string value) { }
    }

    private sealed class Toasts : IAccessoryToastSink
    {
        public void Show(string title, string body, string iconUri, string launchArguments, bool silent, string? audioUri = null)
        {
        }
    }
}
