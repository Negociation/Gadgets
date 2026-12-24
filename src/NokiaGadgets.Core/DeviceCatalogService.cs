using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class DeviceCatalogService
{
    private readonly IBluetoothScanner _scanner;
    private readonly IDeviceStore _store;

    public DeviceCatalogService(IBluetoothScanner scanner, IDeviceStore store)
    {
        _scanner = scanner ?? throw new ArgumentNullException(nameof(scanner));
        _store = store ?? throw new ArgumentNullException(nameof(store));
    }

    public async Task<IReadOnlyList<DeviceTile>> LoadListingAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        var stored = await _store.LoadAsync().ConfigureAwait(false);
        return await CreateVisibleTilesAsync(stored).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DeviceTile>> RefreshAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        var scanStartedUtc = DateTime.UtcNow;
        var scanned = await _scanner.GetConnectedDevicesAsync().ConfigureAwait(false);
        var stored = await _store.LoadAsync().ConfigureAwait(false);
        var updatedAtUtc = await _store.LoadUpdatedAtUtcAsync().ConfigureAwait(false);
        var connected = LiveListingScanMerge.PreserveNewerLiveConnections(
            scanned,
            stored,
            updatedAtUtc,
            scanStartedUtc);
        await _store.SaveAsync(connected).ConfigureAwait(false);
        return await CreateVisibleTilesAsync(connected).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DeviceTile>> MarkBluetoothDisconnectedAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        var stored = await _store.LoadAsync().ConfigureAwait(false);
        var updated = stored.Select(BluetoothRadioOffListing.Apply).ToList();
        await _store.SaveAsync(updated).ConfigureAwait(false);
        return await CreateVisibleTilesAsync(updated).ConfigureAwait(false);
    }

    public async Task<bool> ApplyConnectionChangeAsync(ConnectedDevice change)
    {
        if (change is null)
        {
            throw new ArgumentNullException(nameof(change));
        }

        await _store.InitializeAsync().ConfigureAwait(false);
        var stored = (await _store.LoadAsync().ConfigureAwait(false)).ToList();
        var index = stored.FindIndex(device =>
            string.Equals(device.BluetoothAddress, change.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
        if (index < 0)
        {
            return false;
        }

        var current = stored[index];
        var updated = current.WithConnection(
            change.IsConnected,
            change.IsConnected ? change.BatteryPercent ?? current.BatteryPercent : null,
            change.IsConnected && current.IsCharging);
        await _store.UpdateAsync(updated).ConfigureAwait(false);
        return true;
    }

    public async Task<ConnectedDevice?> FindAsync(string bluetoothAddress)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        var devices = await MergeAsync(await _store.LoadAsync().ConfigureAwait(false)).ConfigureAwait(false);
        return devices.FirstOrDefault(device =>
            string.Equals(device.BluetoothAddress, normalized, StringComparison.OrdinalIgnoreCase));
    }

    public async Task HideAsync(string bluetoothAddress)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        await _store.HideAsync(bluetoothAddress).ConfigureAwait(false);
    }

    public async Task SetPinnedAsync(string bluetoothAddress, bool isPinned)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        await _store.SetPinnedAsync(bluetoothAddress, isPinned).ConfigureAwait(false);
    }

    public async Task<bool> IsPinnedAsync(string bluetoothAddress)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        return await _store.IsPinnedAsync(bluetoothAddress).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<string>> LoadPinnedAddressesAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        return await _store.LoadPinnedAddressesAsync().ConfigureAwait(false);
    }

    public async Task SetOobeCompletedAsync(string bluetoothAddress, bool completed)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        await _store.SetOobeCompletedAsync(bluetoothAddress, completed).ConfigureAwait(false);
    }

    public async Task<bool> IsOobeCompletedAsync(string bluetoothAddress)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        return await _store.IsOobeCompletedAsync(bluetoothAddress).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ConnectedDevice>> LoadStoredDevicesAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        return await MergeAsync(await _store.LoadAsync().ConfigureAwait(false)).ConfigureAwait(false);
    }

    public async Task SaveNfcTagAsync(NfcAccessoryTag tag)
    {
        if (tag is null)
        {
            throw new ArgumentNullException(nameof(tag));
        }

        await _store.InitializeAsync().ConfigureAwait(false);
        await _store.SaveNfcAccessoryAsync(new NfcAccessory(tag.SerialNumber, tag.ProductCode, tag.DeviceName, tag.Kind))
            .ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<ConnectedDevice>> MergeAsync(IReadOnlyList<ConnectedDevice> bluetoothDevices)
    {
        var nfc = await _store.LoadNfcAccessoriesAsync().ConfigureAwait(false);
        return bluetoothDevices
            .Concat(nfc.Select(accessory => accessory.ToConnectedDevice()))
            .ToList();
    }

    private async Task<IReadOnlyList<DeviceTile>> CreateVisibleTilesAsync(IReadOnlyList<ConnectedDevice> bluetoothDevices)
    {
        var merged = await MergeAsync(bluetoothDevices).ConfigureAwait(false);
        var hidden = await _store.LoadHiddenAddressesAsync().ConfigureAwait(false);
        return DeviceTileFactory.Create(DeviceVisibility.ExcludeRemoved(merged, hidden));
    }
}
