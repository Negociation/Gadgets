using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Services;
using Windows.Devices.Bluetooth;
using Windows.Devices.Enumeration;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public interface ILiveAccessorySource : IDisposable
    {
        TimeSpan Interval { get; }

        bool WatchesFiles { get; }

        Task<IReadOnlyList<AccessoryLiveSnapshot>> ReadAsync(DeviceCatalogService catalog);

        void Start(Action changed);

        // Cheap foreground check that wakes the loop when published files change.
        string ReadSignal();
    }

    public sealed class DeviceHubLiveAccessorySource : ILiveAccessorySource
    {
        private static readonly TimeSpan ReadInterval = TimeSpan.FromSeconds(2);

        public TimeSpan Interval => ReadInterval;

        public bool WatchesFiles => true;

        public async Task<IReadOnlyList<AccessoryLiveSnapshot>> ReadAsync(DeviceCatalogService catalog)
        {
            var files = await WinRtDeviceHubDropReader.ReadAsync().ConfigureAwait(false);
            var radioOn = WinRtBluetoothRadioMonitor.Shared.IsOn;
            var result = new Dictionary<string, AccessoryLiveSnapshot>(StringComparer.OrdinalIgnoreCase);
            foreach (var file in files)
            {
                result[file.BluetoothAddress] = AccessoryLiveSnapshot.FromDeviceHub(file, radioOn);
            }

            var stored = await catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
            foreach (var device in stored)
            {
                if (result.ContainsKey(device.BluetoothAddress)
                    || !device.IsConnected
                    || !ConnectedDevice.IsBluetoothAddress(device.BluetoothAddress))
                {
                    continue;
                }

                if (!radioOn)
                {
                    result[device.BluetoothAddress] = new AccessoryLiveSnapshot(device.BluetoothAddress, false, null, false);
                    continue;
                }

                var battery = DeviceHubServiceBattery.ReadHandsFree(device, DeviceHubServiceContract.HandsFreeBatteryFolder);
                if (battery.HasValue)
                {
                    result[device.BluetoothAddress] = new AccessoryLiveSnapshot(device.BluetoothAddress, true, battery, null);
                }
            }

            return LiveAccessoryFilter.ExcludeMocks(result.Values);
        }

        public void Start(Action changed)
        {
        }

        public string ReadSignal()
        {
            var local = ApplicationData.Current.LocalFolder.Path;
            var signal = new StringBuilder();
            AppendFolder(signal, Path.Combine(local, DeviceHubServiceContract.DropFolderName), "*");
            AppendFolder(signal, DeviceHubServiceContract.MailboxDropFolder, "*");
            AppendFolder(signal, Path.Combine(local, DeviceHubEventQueue.FolderName), "*.evt");
            AppendFolder(signal, Path.Combine(DeviceHubServiceContract.MailboxFolder, DeviceHubEventQueue.FolderName), "*.evt");
            AppendFolder(signal, DeviceHubServiceContract.HandsFreeBatteryFolder, "*");
            AppendFolder(signal, local, "service-battery-*.txt");
            return signal.ToString();
        }

        private static void AppendFolder(StringBuilder signal, string folder, string pattern)
        {
            try
            {
                var directory = new DirectoryInfo(folder);
                if (!directory.Exists)
                {
                    return;
                }

                foreach (var file in directory.EnumerateFiles(pattern).OrderBy(item => item.Name, StringComparer.OrdinalIgnoreCase))
                {
                    signal.Append(file.Name).Append('|')
                        .Append(file.LastWriteTimeUtc.Ticks).Append('|')
                        .Append(file.Length).Append(';');
                }
            }
            catch (IOException)
            {
                // The service may be replacing files; periodic polling remains active.
            }
            catch (UnauthorizedAccessException)
            {
                // The other copy of the Device Hub data may still be readable.
            }
        }

        public void Dispose()
        {
        }
    }

    public class WindowsLiveAccessorySource : ILiveAccessorySource
    {
        private static readonly TimeSpan ReadInterval = TimeSpan.FromSeconds(4);
        private static readonly string[] Properties = { HandsFreeBattery.BatteryLifeProperty };
        private readonly object _gate = new object();
        private readonly List<DeviceWatcher> _watchers = new List<DeviceWatcher>();
        private Action _changed;
        private bool _disposed;

        public TimeSpan Interval => ReadInterval;

        public bool WatchesFiles => false;

        protected virtual bool ShouldRead() => true;

        public async Task<IReadOnlyList<AccessoryLiveSnapshot>> ReadAsync(DeviceCatalogService catalog)
        {
            if (!ShouldRead())
            {
                return Array.Empty<AccessoryLiveSnapshot>();
            }

            var folder = ApplicationData.Current.LocalFolder.Path;
            var stored = await catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
            var wanted = new HashSet<string>(
                stored.Where(device => ConnectedDevice.IsBluetoothAddress(device.BluetoothAddress))
                    .Select(device => device.BluetoothAddress)
                    .Where(address => !BluetoothDisconnectHoldStore.Contains(folder, address)),
                StringComparer.OrdinalIgnoreCase);
            var result = new Dictionary<string, AccessoryLiveSnapshot>(StringComparer.OrdinalIgnoreCase);
            if (wanted.Count == 0)
            {
                return Array.Empty<AccessoryLiveSnapshot>();
            }

            if (!WinRtBluetoothRadioMonitor.Shared.IsOn)
            {
                return LiveAccessoryFilter.ExcludeMocks(
                    wanted.Select(address => new AccessoryLiveSnapshot(address, false, null, false)));
            }

            await ReadTransportAsync(false, wanted, result).ConfigureAwait(false);
            await ReadTransportAsync(true, wanted, result).ConfigureAwait(false);
            return LiveAccessoryFilter.ExcludeMocks(result.Values);
        }

        private static async Task ReadTransportAsync(
            bool lowEnergy,
            HashSet<string> wanted,
            IDictionary<string, AccessoryLiveSnapshot> result)
        {
            var selector = lowEnergy
                ? BluetoothLEDevice.GetDeviceSelectorFromPairingState(true)
                : BluetoothDevice.GetDeviceSelectorFromPairingState(true);
            var found = await DeviceInformation.FindAllAsync(selector, Properties);
            foreach (var info in found)
            {
                var knownAddress = AddressFromId(info.Id);
                if (knownAddress != null && !wanted.Contains(knownAddress))
                {
                    continue;
                }

                string address;
                bool connected;
                if (lowEnergy)
                {
                    using (var device = await BluetoothLEDevice.FromIdAsync(info.Id))
                    {
                        if (device == null)
                        {
                            continue;
                        }

                        address = ConnectedDevice.NormalizeAddress(device.BluetoothAddress.ToString("X12"));
                        connected = device.ConnectionStatus == BluetoothConnectionStatus.Connected;
                    }
                }
                else
                {
                    using (var device = await BluetoothDevice.FromIdAsync(info.Id))
                    {
                        if (device == null)
                        {
                            continue;
                        }

                        address = ConnectedDevice.NormalizeAddress(device.BluetoothAddress.ToString("X12"));
                        connected = device.ConnectionStatus == BluetoothConnectionStatus.Connected;
                    }
                }

                if (!wanted.Contains(address))
                {
                    continue;
                }

                int? battery = null;
                if (connected && info.Properties != null && info.Properties.ContainsKey(HandsFreeBattery.BatteryLifeProperty))
                {
                    battery = HandsFreeBattery.TryReadPercent(info.Properties[HandsFreeBattery.BatteryLifeProperty]);
                }

                AccessoryLiveSnapshot existing;
                if (result.TryGetValue(address, out existing))
                {
                    if (existing.IsConnected && !connected)
                    {
                        continue;
                    }

                    if (existing.IsConnected && connected && !battery.HasValue)
                    {
                        battery = existing.BatteryPercent;
                    }
                }

                result[address] = new AccessoryLiveSnapshot(address, connected, battery, null);
            }
        }

        internal static string AddressFromId(string id)
        {
            if (string.IsNullOrEmpty(id))
            {
                return null;
            }

            var separator = id.LastIndexOf('-');
            if (separator < 0 || separator == id.Length - 1)
            {
                return null;
            }

            var candidate = id.Substring(separator + 1);
            return ConnectedDevice.IsBluetoothAddress(candidate)
                ? ConnectedDevice.NormalizeAddress(candidate)
                : null;
        }

        public virtual void Start(Action changed)
        {
            lock (_gate)
            {
                if (_disposed)
                {
                    return;
                }

                _changed = changed;
                StartWatcher(BluetoothDevice.GetDeviceSelectorFromPairingState(true));
                StartWatcher(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true));
            }
        }

        private void StartWatcher(string selector)
        {
            try
            {
                var watcher = DeviceInformation.CreateWatcher(selector, Properties);
                watcher.Added += OnAdded;
                watcher.Updated += OnUpdated;
                watcher.Removed += OnRemoved;
                watcher.Start();
                _watchers.Add(watcher);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("live-listing", exception);
            }
        }

        private void OnAdded(DeviceWatcher sender, DeviceInformation args) => Signal(sender);

        private void OnUpdated(DeviceWatcher sender, DeviceInformationUpdate args) => Signal(sender);

        private void OnRemoved(DeviceWatcher sender, DeviceInformationUpdate args) => Signal(sender);

        private void Signal(DeviceWatcher sender)
        {
            // Initial enumeration is covered by the first foreground read.
            if (sender.Status == DeviceWatcherStatus.Started)
            {
                _changed?.Invoke();
            }
        }

        public string ReadSignal() => string.Empty;

        public void Dispose()
        {
            lock (_gate)
            {
                _disposed = true;
                _changed = null;
                foreach (var watcher in _watchers)
                {
                    try
                    {
                        watcher.Added -= OnAdded;
                        watcher.Updated -= OnUpdated;
                        watcher.Removed -= OnRemoved;
                        if (watcher.Status == DeviceWatcherStatus.Started
                            || watcher.Status == DeviceWatcherStatus.EnumerationCompleted)
                        {
                            watcher.Stop();
                        }
                    }
                    catch (Exception exception)
                    {
                        RuntimeDiagnosticLog.Write("live-listing", exception);
                    }
                }

                _watchers.Clear();
            }
        }
    }

    public sealed class DesktopLiveAccessorySource : WindowsLiveAccessorySource
    {
        // The full-trust Monitor owns live monitoring while its heartbeat is alive.
        protected override bool ShouldRead() => !WinRtMonitorHeartbeat.IsAlive();

        public override void Start(Action changed)
        {
            // Desktop Monitor messages and SQLite synchronization update the listing.
        }
    }

    internal static class LiveAccessoryFilter
    {
        public static IReadOnlyList<AccessoryLiveSnapshot> ExcludeMocks(IEnumerable<AccessoryLiveSnapshot> snapshots)
        {
            var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, BluetoothMockDeviceCatalog.FileName);
            if (!File.Exists(path))
            {
                return snapshots.ToList();
            }

            var mocks = BluetoothMockDeviceCatalog.Parse(File.ReadAllText(path));
            return snapshots
                .Where(snapshot => !BluetoothMockDeviceCatalog.Contains(mocks, snapshot.BluetoothAddress))
                .ToList();
        }
    }
}
