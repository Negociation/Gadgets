using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Storage;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtTreasureTagAlertWatcher
    {
        private static readonly TimeSpan GattRefreshInterval = TimeSpan.FromSeconds(4);
        private static readonly TimeSpan LoopInterval = TimeSpan.FromMilliseconds(250);

        private readonly TreasureTagAlertCoordinator _alerts;
        private readonly Func<Task<IReadOnlyList<ConnectedDevice>>> _loadDevices;
        private readonly Dictionary<string, Subscription> _subscriptions =
            new Dictionary<string, Subscription>(StringComparer.OrdinalIgnoreCase);
        private bool _running;
        private DateTime _nextGattRefreshUtc = DateTime.MinValue;
        private static readonly List<WeakReference<WinRtTreasureTagAlertWatcher>> Watchers =
            new List<WeakReference<WinRtTreasureTagAlertWatcher>>();
        private readonly object _subscriptionGate = new object();

        public WinRtTreasureTagAlertWatcher(
            TreasureTagAlertCoordinator alerts,
            Func<Task<IReadOnlyList<ConnectedDevice>>> loadDevices)
        {
            _alerts = alerts ?? throw new ArgumentNullException(nameof(alerts));
            _loadDevices = loadDevices ?? throw new ArgumentNullException(nameof(loadDevices));
            lock (Watchers)
            {
                Watchers.Add(new WeakReference<WinRtTreasureTagAlertWatcher>(this));
            }
        }

        public static void ReleaseDevice(string bluetoothAddress)
        {
            var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            lock (Watchers)
            {
                for (var index = Watchers.Count - 1; index >= 0; index--)
                {
                    WinRtTreasureTagAlertWatcher watcher;
                    if (Watchers[index].TryGetTarget(out watcher))
                    {
                        watcher.Detach(normalized);
                    }
                    else
                    {
                        Watchers.RemoveAt(index);
                    }
                }
            }
        }

        public void Start()
        {
            if (_running)
            {
                return;
            }

            _running = true;
            _ = RunAsync();
        }

        public void Stop()
        {
            _running = false;
            lock (_subscriptionGate)
            {
                foreach (var subscription in _subscriptions.Values)
                {
                    subscription.Dispose();
                }

                _subscriptions.Clear();
            }
        }

        private async Task RunAsync()
        {
            while (_running)
            {
                try
                {
                    if (DateTime.UtcNow >= _nextGattRefreshUtc)
                    {
                        await RefreshAsync().ConfigureAwait(false);
                        _nextGattRefreshUtc = DateTime.UtcNow + GattRefreshInterval;
                    }

                    PollMockKeyPress();
                }
                catch (Exception exception)
                {
                    RuntimeExceptionLog.Write("WinRtTreasureTagAlertWatcher.Run", exception);
                }

                await Task.Delay(LoopInterval).ConfigureAwait(false);
            }
        }

        private async Task RefreshAsync()
        {
            if (WinRtMonitoringComposition.Foreground.Context.Platform != MonitoringPlatform.Desktop)
            {
                WinRtTreasureTagBackground.RequestSynchronization();
            }

            var devices = await _loadDevices().ConfigureAwait(false);
            var wanted = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var device in devices)
            {
                var profile = NokiaAccessoryCatalog.Resolve(device);
                if (!TreasureTagGattListenPolicy.ShouldListen(profile.Kind))
                {
                    continue;
                }

                var folder = ApplicationData.Current.LocalFolder.Path;
                if (!TreasureTagConnectionPolicy.ShouldMaintain(
                    profile.Kind,
                    BluetoothManualDisconnectStore.Contains(folder, device.BluetoothAddress),
                    BluetoothDisconnectHoldStore.Contains(folder, device.BluetoothAddress)))
                {
                    continue;
                }

                wanted.Add(device.BluetoothAddress);
                bool attached;
                lock (_subscriptionGate)
                {
                    attached = _subscriptions.TryGetValue(device.BluetoothAddress, out var existing);
                    if (attached && existing.ShouldReplace())
                    {
                        existing.Dispose();
                        _subscriptions.Remove(device.BluetoothAddress);
                        attached = false;
                    }
                }

                if (!attached)
                {
                    await AttachAsync(device, profile.Kind).ConfigureAwait(false);
                }
            }

            List<string> current;
            lock (_subscriptionGate)
            {
                current = new List<string>(_subscriptions.Keys);
            }

            foreach (var address in current)
            {
                if (!wanted.Contains(address))
                {
                    Detach(address);
                }
            }
        }

        private void PollMockKeyPress()
        {
            var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, BluetoothMockKeyPressCatalog.FileName);
            if (!File.Exists(path))
            {
                return;
            }

            var text = File.ReadAllText(path);
            var notice = BluetoothMockKeyPressCatalog.TryParse(text);
            if (notice == null || !TreasureTagAlertPolicy.IsPressed(notice.Value))
            {
                File.Delete(path);
                return;
            }

            Subscription subscription;
            lock (_subscriptionGate)
            {
                if (!_subscriptions.TryGetValue(notice.BluetoothAddress, out subscription) || !subscription.IsMock)
                {
                    return;
                }
            }

            File.Delete(path);
            _alerts.HandleKeyPress(
                ConnectedDevice.Create(subscription.Address, subscription.Name, isConnected: true),
                notice.Value);
        }

        private async Task AttachAsync(ConnectedDevice device, AccessoryKind kind)
        {
            if (BluetoothMockDeviceCatalog.Contains(ReadMockDevices(), device.BluetoothAddress))
            {
                lock (_subscriptionGate)
                {
                    _subscriptions[device.BluetoothAddress] = Subscription.ForMock(device.BluetoothAddress, device.Name);
                }
                return;
            }

            var address = Convert.ToUInt64(device.BluetoothAddress.Replace(":", string.Empty), 16);
            var lowEnergy = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
            if (lowEnergy == null || lowEnergy.ConnectionStatus != BluetoothConnectionStatus.Connected)
            {
                lowEnergy?.Dispose();
                return;
            }

            var subscription = new Subscription(device.BluetoothAddress, device.Name, lowEnergy);
            try
            {
                subscription.WatchConnection();
                if (TreasureTagAlertPolicy.AppliesToFindPhone(kind))
                {
                    await WriteKeyPressModeAsync(subscription).ConfigureAwait(false);
                    subscription.KeyPress = await SubscribeAsync(
                        subscription,
                        NokiaUuids.KeyPress,
                        buffer => OnKeyPress(subscription, buffer)).ConfigureAwait(false);
                }

                if (TreasureTagAlertPolicy.AppliesToMotion(kind))
                {
                    subscription.Motion = await SubscribeAsync(
                        subscription,
                        NokiaUuids.MotionSensorAlert,
                        buffer => OnMotion(subscription, buffer)).ConfigureAwait(false);
                }

                if (!TreasureTagGattListenPolicy.ShouldRetain(
                    kind,
                    subscription.KeyPress != null,
                    subscription.Motion != null))
                {
                    subscription.Dispose();
                    return;
                }

                var folder = ApplicationData.Current.LocalFolder.Path;
                var currentDevices = await _loadDevices().ConfigureAwait(false);
                var stillWanted = false;
                foreach (var current in currentDevices)
                {
                    if (string.Equals(current.BluetoothAddress, device.BluetoothAddress, StringComparison.OrdinalIgnoreCase))
                    {
                        stillWanted = true;
                        break;
                    }
                }

                lock (_subscriptionGate)
                {
                    if (!stillWanted || BluetoothDisconnectHoldStore.Contains(folder, device.BluetoothAddress)
                        || BluetoothManualDisconnectStore.Contains(folder, device.BluetoothAddress))
                    {
                        subscription.Dispose();
                        return;
                    }

                    _subscriptions[device.BluetoothAddress] = subscription;
                }
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtTreasureTagAlertWatcher.Subscribe", exception);
                subscription.Dispose();
            }
        }

        private void OnKeyPress(Subscription subscription, IBuffer buffer)
        {
            if (subscription.IsDisposed)
            {
                return;
            }

            _alerts.HandleKeyPress(
                ConnectedDevice.Create(subscription.Address, subscription.Name, isConnected: true),
                ReadByte(buffer));
        }

        private void OnMotion(Subscription subscription, IBuffer buffer)
        {
            if (subscription.IsDisposed)
            {
                return;
            }

            _alerts.HandleMotion(
                ConnectedDevice.Create(subscription.Address, subscription.Name, isConnected: true),
                ReadByte(buffer));
        }

        private static IReadOnlyList<ConnectedDevice> ReadMockDevices()
        {
            try
            {
                var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, BluetoothMockDeviceCatalog.FileName);
                if (!File.Exists(path))
                {
                    return Array.Empty<ConnectedDevice>();
                }

                return BluetoothMockDeviceCatalog.Parse(File.ReadAllText(path));
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtTreasureTagAlertWatcher.ReadMockDevices", exception);
                return Array.Empty<ConnectedDevice>();
            }
        }

        private static async Task WriteKeyPressModeAsync(Subscription subscription)
        {
            var characteristic = await FindCharacteristicAsync(subscription, NokiaUuids.PreciousApplication).ConfigureAwait(false);
            if (characteristic == null)
            {
                return;
            }

            var writer = new DataWriter();
            writer.WriteByte(TreasureTagAlertPolicy.KeyPressMode);
            await characteristic.WriteValueAsync(writer.DetachBuffer(), GattWriteOption.WriteWithoutResponse);
        }

        private static async Task<GattCharacteristic> SubscribeAsync(
            Subscription subscription,
            Guid characteristicUuid,
            Action<IBuffer> onValue)
        {
            var characteristic = await FindCharacteristicAsync(subscription, characteristicUuid).ConfigureAwait(false);
            if (characteristic == null)
            {
                return null;
            }

            var status = await characteristic.WriteClientCharacteristicConfigurationDescriptorAsync(
                GattClientCharacteristicConfigurationDescriptorValue.Notify);
            if (status != GattCommunicationStatus.Success)
            {
                return null;
            }

            characteristic.ValueChanged += (_, args) =>
            {
                if (args.CharacteristicValue != null)
                {
                    onValue(args.CharacteristicValue);
                }
            };
            return characteristic;
        }

        private static async Task<GattCharacteristic> FindCharacteristicAsync(Subscription subscription, Guid characteristicUuid)
        {
            var services = await subscription.Device.GetGattServicesForUuidAsync(NokiaUuids.NokiaConfig, BluetoothCacheMode.Uncached);
            foreach (var service in services.Services)
            {
                subscription.Services.Add(service);
            }

            if (services.Status != GattCommunicationStatus.Success || services.Services.Count == 0)
            {
                return null;
            }

            var characteristics = await services.Services[0]
                .GetCharacteristicsForUuidAsync(characteristicUuid, BluetoothCacheMode.Uncached);
            if (characteristics.Status != GattCommunicationStatus.Success || characteristics.Characteristics.Count == 0)
            {
                return null;
            }

            return characteristics.Characteristics[0];
        }

        private static byte ReadByte(IBuffer buffer)
        {
            if (buffer == null || buffer.Length == 0)
            {
                return 0;
            }

            return DataReader.FromBuffer(buffer).ReadByte();
        }

        private void Detach(string address)
        {
            lock (_subscriptionGate)
            {
                if (!_subscriptions.TryGetValue(address, out var subscription))
                {
                    return;
                }

                subscription.Dispose();
                _subscriptions.Remove(address);
            }
        }

        private sealed class Subscription : IDisposable
        {
            private Subscription(string address, string name, BluetoothLEDevice device, bool isMock)
            {
                Address = address;
                Name = name ?? string.Empty;
                Device = device;
                IsMock = isMock;
            }

            public static Subscription ForMock(string address, string name)
            {
                return new Subscription(address, name, null, true);
            }

            public Subscription(string address, string name, BluetoothLEDevice device)
                : this(address, name, device, false)
            {
            }

            public string Address { get; }

            public string Name { get; }

            public BluetoothLEDevice Device { get; }

            public bool IsMock { get; }

            public GattCharacteristic KeyPress { get; set; }

            public GattCharacteristic Motion { get; set; }

            public List<GattDeviceService> Services { get; } = new List<GattDeviceService>();

            private readonly TreasureTagSubscriptionState _connection = new TreasureTagSubscriptionState();
            private volatile bool _disposed;

            public bool IsDisposed => _disposed;

            public void WatchConnection()
            {
                Device.ConnectionStatusChanged += OnConnectionStatusChanged;
                _connection.Observe(Device.ConnectionStatus == BluetoothConnectionStatus.Connected);
            }

            public bool ShouldReplace()
            {
                return !IsMock && _connection.ShouldReplace(
                    Device.ConnectionStatus == BluetoothConnectionStatus.Connected);
            }

            private void OnConnectionStatusChanged(BluetoothLEDevice sender, object args)
            {
                if (_disposed)
                {
                    return;
                }

                try
                {
                    _connection.Observe(sender.ConnectionStatus == BluetoothConnectionStatus.Connected);
                }
                catch (Exception exception)
                {
                    RuntimeExceptionLog.Write("WinRtTreasureTagAlertWatcher.ConnectionStatusChanged", exception);
                }
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;
                if (Device != null)
                {
                    Device.ConnectionStatusChanged -= OnConnectionStatusChanged;
                }

                foreach (var service in Services)
                {
                    service.Dispose();
                }

                Services.Clear();
                Device?.Dispose();
            }
        }
    }
}
