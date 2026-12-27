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

    public Task<IReadOnlyList<DeviceTile>> RefreshAsync()
    {
        return RefreshAsync(null);
    }

    public async Task<IReadOnlyList<DeviceTile>> RefreshAsync(
        Func<IReadOnlyList<DeviceTile>, Task>? discovered)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        var deletions = _store as IDeviceDeletionStore;
        var token = deletions == null
            ? null
            : await deletions.CaptureDeletionTokenAsync().ConfigureAwait(false);
        var scanStartedUtc = DateTime.UtcNow;
        IReadOnlyList<ConnectedDevice> scanned;
        if (discovered != null && _scanner is IProgressiveBluetoothScanner progressive)
        {
            scanned = await progressive.ScanAsync(async devices =>
            {
                // Show connection changes before slow battery reads finish.
                // The final scan remains the only persisted snapshot.
                var previous = await _store.LoadAsync().ConfigureAwait(false);
                var times = await _store.LoadUpdatedAtUtcAsync().ConfigureAwait(false);
                var previousByAddress = previous.ToDictionary(
                    device => device.BluetoothAddress,
                    StringComparer.OrdinalIgnoreCase);
                var preview = devices.Select(device =>
                {
                    if (device.IsConnected
                        && device.BatteryPercent == null
                        && previousByAddress.TryGetValue(device.BluetoothAddress, out var known)
                        && known.IsConnected
                        && known.BatteryPercent != null)
                    {
                        return device.WithConnection(true, known.BatteryPercent, device.IsCharging || known.IsCharging);
                    }

                    return device;
                }).ToList();
                var merged = LiveListingScanMerge.PreserveNewerLiveConnections(
                    preview,
                    previous,
                    times,
                    scanStartedUtc);
                await discovered(await CreateVisibleTilesAsync(merged).ConfigureAwait(false)).ConfigureAwait(false);
            }).ConfigureAwait(false);
        }
        else
        {
            scanned = await _scanner.GetConnectedDevicesAsync().ConfigureAwait(false);
        }
        var stored = await _store.LoadAsync().ConfigureAwait(false);
        var updatedAtUtc = await _store.LoadUpdatedAtUtcAsync().ConfigureAwait(false);
        var connected = LiveListingScanMerge.PreserveNewerLiveConnections(
            scanned,
            stored,
            updatedAtUtc,
            scanStartedUtc);
        if (deletions != null && token != null)
        {
            connected = await deletions.SaveScanAsync(connected, token).ConfigureAwait(false);
        }
        else
        {
            await _store.SaveAsync(connected).ConfigureAwait(false);
        }

        return await CreateVisibleTilesAsync(connected).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<DeviceTile>> MarkBluetoothDisconnectedAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        var deletions = _store as IDeviceDeletionStore;
        var token = deletions == null
            ? null
            : await deletions.CaptureDeletionTokenAsync().ConfigureAwait(false);
        var stored = await _store.LoadAsync().ConfigureAwait(false);
        var updated = stored.Select(BluetoothRadioOffListing.Apply).ToList();
        if (deletions != null && token != null)
        {
            await deletions.MarkDeletedBluetoothDevicesDisconnectedAsync().ConfigureAwait(false);
            await deletions.SaveSnapshotAsync(updated, token).ConfigureAwait(false);
        }
        else
        {
            await _store.SaveAsync(updated).ConfigureAwait(false);
        }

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

    public async Task<ConnectedDevice?> ApplyBatteryAsync(string bluetoothAddress, SharedGattBatterySnapshot battery)
    {
        if (battery?.Percent == null)
        {
            return null;
        }

        await _store.InitializeAsync().ConfigureAwait(false);
        var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        if (await IsHiddenAsync(address).ConfigureAwait(false))
        {
            return null;
        }

        var stored = await _store.LoadAsync().ConfigureAwait(false);
        var current = stored.FirstOrDefault(device =>
            string.Equals(device.BluetoothAddress, address, StringComparison.OrdinalIgnoreCase));
        if (current == null || !current.IsConnected)
        {
            return null;
        }

        var updated = current.WithConnection(true, battery.Percent, current.IsCharging || battery.IsCharging);
        await _store.UpdateAsync(updated).ConfigureAwait(false);
        return updated;
    }

    public async Task<ConnectedDevice?> ApplyLiveBatteryAsync(ConnectedDevice battery)
    {
        if (battery is null)
        {
            throw new ArgumentNullException(nameof(battery));
        }

        await _store.InitializeAsync().ConfigureAwait(false);
        if (await IsHiddenAsync(battery.BluetoothAddress).ConfigureAwait(false))
        {
            return null;
        }

        var current = (await _store.LoadAsync().ConfigureAwait(false)).FirstOrDefault(device =>
            string.Equals(device.BluetoothAddress, battery.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
        if (current == null || !current.IsConnected || !battery.IsConnected)
        {
            return null;
        }

        var updated = current.WithConnection(
            true,
            battery.BatteryPercent ?? current.BatteryPercent,
            battery.IsCharging);
        await _store.UpdateAsync(updated).ConfigureAwait(false);
        return updated;
    }

    public async Task AddFromConnectionAsync(ConnectedDevice device)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        await _store.InitializeAsync().ConfigureAwait(false);
        await _store.UpdateAsync(device).ConfigureAwait(false);
    }

    public async Task<bool> IsHiddenAsync(string bluetoothAddress)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        var hidden = await _store.LoadHiddenAddressesAsync().ConfigureAwait(false);
        return hidden.Any(address => string.Equals(address, bluetoothAddress, StringComparison.OrdinalIgnoreCase));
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

    public async Task<DeletedDeviceObservation> ObserveDeletedDeviceAsync(
        ConnectedDevice device,
        DateTime? occurredAtUtc = null)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        if (_store is IDeviceDeletionStore deletions)
        {
            return await deletions.ObserveDeletedDeviceAsync(device, occurredAtUtc).ConfigureAwait(false);
        }

        return await IsHiddenAsync(device.BluetoothAddress).ConfigureAwait(false)
            ? DeletedDeviceObservation.StillDeleted
            : DeletedDeviceObservation.NotDeleted;
    }

    public async Task RecordRemovalDisconnectAsync(string bluetoothAddress)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        if (_store is IDeviceDeletionStore deletions)
        {
            await deletions.RecordRemovalDisconnectAsync(bluetoothAddress).ConfigureAwait(false);
        }
    }

    public async Task AddManuallyAsync(ConnectedDevice device)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        await _store.InitializeAsync().ConfigureAwait(false);
        if (_store is IDeviceDeletionStore deletions)
        {
            await deletions.RestoreManuallyAsync(device).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyList<DeletedDevice>> LoadDeletedDevicesAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        return _store is IDeviceDeletionStore deletions
            ? await deletions.LoadDeletedDevicesAsync().ConfigureAwait(false)
            : Array.Empty<DeletedDevice>();
    }

    public async Task<IReadOnlyList<string>> LoadPendingSetupAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        return _store is IDeviceDeletionStore deletions
            ? await deletions.LoadPendingSetupAsync().ConfigureAwait(false)
            : Array.Empty<string>();
    }

    public async Task MarkSetupShownAsync(string bluetoothAddress)
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        if (_store is IDeviceDeletionStore deletions)
        {
            await deletions.MarkSetupShownAsync(bluetoothAddress).ConfigureAwait(false);
        }
    }

    public async Task<IReadOnlyList<string>> ClaimSetupNotificationsAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        return _store is IDeviceDeletionStore deletions
            ? await deletions.ClaimSetupNotificationsAsync().ConfigureAwait(false)
            : Array.Empty<string>();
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
