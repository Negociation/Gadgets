using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Storage;
using Windows.System;

namespace NokiaGadgets.Monitor;

internal sealed class AutoWizardConnectionWatcher
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);

    private readonly SqliteDeviceStore _store;
    private readonly AutoWizardConnectionTracker _tracker = new();
    private bool _primed;

    public AutoWizardConnectionWatcher()
    {
        _store = MonitorDeviceStoreFactory.Create();
    }

    public async Task RunAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        while (Program.ShouldKeepRunning())
        {
            try
            {
                var autoWizardEnabled = Program.IsAutoWizardEnabled();
                if (autoWizardEnabled || Program.ShouldWatchAccessories())
                {
                    await PollAsync(autoWizardEnabled).ConfigureAwait(false);
                }
            }
            catch (Exception exception)
            {
                Program.WriteError(exception);
            }

            await Task.Delay(RefreshInterval).ConfigureAwait(false);
        }
    }

    private async Task PollAsync(bool autoWizardEnabled)
    {
        var snapshots = await ListConnectionsAsync().ConfigureAwait(false);
        await ObserveDeletedDevicesAsync(snapshots).ConfigureAwait(false);
        if (!autoWizardEnabled)
        {
            _primed = false;
            return;
        }

        var pendingSetup = new HashSet<string>(
            await _store.LoadPendingSetupAsync().ConfigureAwait(false),
            StringComparer.OrdinalIgnoreCase);
        await LaunchPendingSetupAsync(snapshots).ConfigureAwait(false);
        if (!_primed)
        {
            _tracker.Prime(snapshots);
            _primed = true;
            return;
        }

        var launched = _tracker.Observe(snapshots, settingEnabled: true);
        foreach (var address in launched)
        {
            if (pendingSetup.Contains(address))
            {
                continue;
            }

            var snapshot = snapshots.FirstOrDefault(item =>
                string.Equals(item.BluetoothAddress, address, StringComparison.OrdinalIgnoreCase));
            if (snapshot == null)
            {
                continue;
            }

            await RememberDeviceAsync(snapshot).ConfigureAwait(false);
            await LaunchWizardAsync(address).ConfigureAwait(false);
        }
    }

    private async Task ObserveDeletedDevicesAsync(List<AutoWizardDeviceSnapshot> snapshots)
    {
        var deleted = (await _store.LoadDeletedDevicesAsync().ConfigureAwait(false))
            .Where(entry => entry.IsDeleted)
            .ToList();
        foreach (var entry in deleted)
        {
            if (!ConnectedDevice.IsBluetoothAddress(entry.BluetoothAddress))
            {
                continue;
            }

            var snapshot = snapshots.FirstOrDefault(item =>
                string.Equals(item.BluetoothAddress, entry.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
            var observed = ConnectedDevice.Create(
                entry.BluetoothAddress,
                snapshot?.Name ?? entry.Name,
                snapshot?.IsConnected ?? false,
                audioLink: snapshot?.IsBluetoothAudio == true ? AudioLink.Bluetooth : AudioLink.None,
                hasMicrophone: snapshot?.IsBluetoothAudio == true);
            var result = await _store.ObserveDeletedDeviceAsync(observed).ConfigureAwait(false);
            if (result == DeletedDeviceObservation.Restored)
            {
                Program.WriteTrace("restored deleted device " + entry.BluetoothAddress);
            }
        }
    }

    private async Task LaunchPendingSetupAsync(List<AutoWizardDeviceSnapshot> snapshots)
    {
        foreach (var address in await _store.ClaimSetupNotificationsAsync().ConfigureAwait(false))
        {
            var device = (await _store.LoadAsync().ConfigureAwait(false))
                .FirstOrDefault(item => string.Equals(item.BluetoothAddress, address, StringComparison.OrdinalIgnoreCase));
            if (device == null)
            {
                continue;
            }

            var snapshot = snapshots.FirstOrDefault(item =>
                string.Equals(item.BluetoothAddress, address, StringComparison.OrdinalIgnoreCase));
            if (AutoWizardPolicy.ShouldLaunch(
                    true,
                    device.IsConnected,
                    await _store.IsOobeCompletedAsync(address).ConfigureAwait(false),
                    false,
                    device.Name,
                    device.AudioLink == AudioLink.Bluetooth || snapshot?.IsBluetoothAudio == true))
            {
                await LaunchWizardAsync(address).ConfigureAwait(false);
            }
        }
    }

    private async Task<List<AutoWizardDeviceSnapshot>> ListConnectionsAsync()
    {
        var hidden = new HashSet<string>(
            await _store.LoadHiddenAddressesAsync().ConfigureAwait(false),
            StringComparer.OrdinalIgnoreCase);
        var devices = new Dictionary<string, AutoWizardDeviceSnapshot>(StringComparer.OrdinalIgnoreCase);

        await AddClassicAsync(devices, hidden).ConfigureAwait(false);
        await AddLowEnergyAsync(devices, hidden).ConfigureAwait(false);
        return devices.Values.ToList();
    }

    private async Task AddClassicAsync(
        Dictionary<string, AutoWizardDeviceSnapshot> devices,
        HashSet<string> hidden)
    {
        var found = await DeviceInformation.FindAllAsync(BluetoothDevice.GetDeviceSelectorFromPairingState(true));
        foreach (var info in found)
        {
            var device = await BluetoothDevice.FromIdAsync(info.Id);
            if (device == null)
            {
                continue;
            }

            try
            {
                var classOfDevice = device.ClassOfDevice == null ? (uint?)null : device.ClassOfDevice.RawValue;
                await AddSnapshotAsync(
                    devices,
                    hidden,
                    FormatAddress(device.BluetoothAddress),
                    device.Name ?? info.Name,
                    device.ConnectionStatus == BluetoothConnectionStatus.Connected,
                    GenericAudioDiscovery.IsBluetoothAudio(classOfDevice, hasHandsFree: false, hasAudioEndpoint: false)).ConfigureAwait(false);
            }
            finally
            {
                device.Dispose();
            }
        }
    }

    private async Task AddLowEnergyAsync(
        Dictionary<string, AutoWizardDeviceSnapshot> devices,
        HashSet<string> hidden)
    {
        var found = await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true));
        foreach (var info in found)
        {
            var device = await BluetoothLEDevice.FromIdAsync(info.Id);
            if (device == null)
            {
                continue;
            }

            try
            {
                await AddSnapshotAsync(
                    devices,
                    hidden,
                    FormatAddress(device.BluetoothAddress),
                    device.Name ?? info.Name,
                    device.ConnectionStatus == BluetoothConnectionStatus.Connected).ConfigureAwait(false);
            }
            finally
            {
                device.Dispose();
            }
        }
    }

    private async Task AddSnapshotAsync(
        Dictionary<string, AutoWizardDeviceSnapshot> devices,
        HashSet<string> hidden,
        string address,
        string name,
        bool connected,
        bool isBluetoothAudio = false)
    {
        var oobeCompleted = await _store.IsOobeCompletedAsync(address).ConfigureAwait(false);
        var snapshot = new AutoWizardDeviceSnapshot(
            address,
            name ?? string.Empty,
            connected,
            oobeCompleted,
            hidden.Contains(address),
            isBluetoothAudio);

        if (!devices.TryGetValue(address, out var existing) || (!existing.IsConnected && connected))
        {
            devices[address] = snapshot;
        }
    }

    private async Task RememberDeviceAsync(AutoWizardDeviceSnapshot snapshot)
    {
        var device = ConnectedDevice.Create(
            snapshot.BluetoothAddress,
            snapshot.Name,
            snapshot.IsConnected,
            audioLink: snapshot.IsBluetoothAudio ? AudioLink.Bluetooth : AudioLink.None,
            hasMicrophone: snapshot.IsBluetoothAudio);
        await _store.UpdateAsync(device).ConfigureAwait(false);
    }

    private static async Task LaunchWizardAsync(string address)
    {
        var uri = new Uri(WizardLaunchUri.For(address));
        Program.WriteTrace("auto-wizard " + uri);
        try
        {
            if (await Launcher.LaunchUriAsync(uri))
            {
                return;
            }
        }
        catch (Exception exception)
        {
            Program.WriteError(exception);
        }

        try
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = uri.OriginalString,
                UseShellExecute = true
            });
        }
        catch (Exception exception)
        {
            Program.WriteError(exception);
        }
    }

    private static string FormatAddress(ulong bluetoothAddress)
    {
        return ConnectedDevice.NormalizeAddress(bluetoothAddress.ToString("X12"));
    }
}
