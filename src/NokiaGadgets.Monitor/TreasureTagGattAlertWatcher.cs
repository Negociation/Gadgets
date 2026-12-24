using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Enumeration;
using Windows.Storage;
using Windows.Storage.Streams;

namespace NokiaGadgets.Monitor;

internal sealed class TreasureTagGattAlertWatcher
{
    private static readonly TimeSpan GattRefreshInterval = TimeSpan.FromSeconds(3);
    private static readonly TimeSpan LoopInterval = TimeSpan.FromMilliseconds(250);

    private readonly AppServiceNoticeClient _client;
    private readonly SqliteDeviceStore _store;
    private readonly Dictionary<string, Subscription> _subscriptions = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, GattSession> _sessions = new(StringComparer.OrdinalIgnoreCase);
    private DateTime _nextGattRefreshUtc = DateTime.MinValue;

    public TreasureTagGattAlertWatcher(AppServiceNoticeClient client)
    {
        _client = client;
        _store = new SqliteDeviceStore(Path.Combine(ApplicationData.Current.LocalFolder.Path, "nokia-gadgets.db"));
    }

    public async Task RunAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        while (Program.ShouldKeepRunning())
        {
            try
            {
                ReleaseHeldSubscriptions();
                if (DateTime.UtcNow >= _nextGattRefreshUtc)
                {
                    await RefreshAsync().ConfigureAwait(false);
                    _nextGattRefreshUtc = DateTime.UtcNow + GattRefreshInterval;
                }

                await PollMockKeyPressAsync().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                Program.WriteError(exception);
            }

            await Task.Delay(LoopInterval).ConfigureAwait(false);
        }
    }

    private async Task RefreshAsync()
    {
        var stored = await _store.LoadAsync().ConfigureAwait(false);
        var hidden = await _store.LoadHiddenAddressesAsync().ConfigureAwait(false);
        var hiddenSet = new HashSet<string>(hidden, StringComparer.OrdinalIgnoreCase);
        var mocks = ReadMockDevices();
        var wanted = new Dictionary<string, ConnectedDevice>(StringComparer.OrdinalIgnoreCase);
        foreach (var device in stored)
        {
            if (hiddenSet.Contains(device.BluetoothAddress))
            {
                continue;
            }

            var profile = NokiaAccessoryCatalog.Resolve(device);
            var folder = ApplicationData.Current.LocalFolder.Path;
            if (TreasureTagConnectionPolicy.ShouldMaintain(
                profile.Kind,
                BluetoothManualDisconnectStore.Contains(folder, device.BluetoothAddress),
                BluetoothDisconnectHoldStore.Contains(folder, device.BluetoothAddress)))
            {
                wanted[device.BluetoothAddress] = device;
            }
        }

        foreach (var address in _subscriptions.Keys.ToList())
        {
            if (!wanted.ContainsKey(address))
            {
                Detach(address);
            }
        }

        foreach (var address in _sessions.Keys.ToList())
        {
            if (!wanted.ContainsKey(address))
            {
                ReleaseSession(address);
            }
        }

        foreach (var pair in wanted)
        {
            await MaintainAsync(pair.Key).ConfigureAwait(false);
            if (_subscriptions.ContainsKey(pair.Key))
            {
                continue;
            }

            if (BluetoothMockDeviceCatalog.Contains(mocks, pair.Key))
            {
                _subscriptions[pair.Key] = Subscription.ForMock(pair.Key, pair.Value.Name);
                Program.WriteTrace(pair.Key + " treasure-alert mock subscribed");
                continue;
            }

            await AttachAsync(pair.Value).ConfigureAwait(false);
        }
    }

    private async Task PollMockKeyPressAsync()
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

        if (!_subscriptions.TryGetValue(notice.BluetoothAddress, out var subscription) || !subscription.IsMock)
        {
            return;
        }

        File.Delete(path);
        var name = string.IsNullOrWhiteSpace(notice.Name) ? subscription.Name : notice.Name;
        Program.WriteTrace(notice.BluetoothAddress + " treasure-alert key-press");
        await _client.SendAsync(
            new TreasureTagAlertNotice(notice.BluetoothAddress, name, TreasureTagAlertKind.KeyPress, notice.Value))
            .ConfigureAwait(false);
    }

    private async Task AttachAsync(ConnectedDevice stored)
    {
        var found = await DeviceInformation.FindAllAsync(BluetoothLEDevice.GetDeviceSelectorFromPairingState(true));
        foreach (var info in found)
        {
            var device = await BluetoothLEDevice.FromIdAsync(info.Id);
            if (device == null)
            {
                continue;
            }

            var address = ConnectedDevice.NormalizeAddress(device.BluetoothAddress.ToString("X12"));
            if (!string.Equals(address, stored.BluetoothAddress, StringComparison.OrdinalIgnoreCase))
            {
                device.Dispose();
                continue;
            }

            if (device.ConnectionStatus != BluetoothConnectionStatus.Connected)
            {
                device.Dispose();
                continue;
            }

            var profile = NokiaAccessoryCatalog.Resolve(stored);
            var subscription = new Subscription(address, stored.Name, device);
            try
            {
                if (TreasureTagAlertPolicy.AppliesToFindPhone(profile.Kind))
                {
                    await WriteKeyPressModeAsync(device).ConfigureAwait(false);
                    subscription.KeyPress = await SubscribeAsync(
                        device,
                        NokiaUuids.KeyPress,
                        buffer => OnAlert(subscription, TreasureTagAlertKind.KeyPress, buffer)).ConfigureAwait(false);
                }

                if (TreasureTagAlertPolicy.AppliesToMotion(profile.Kind))
                {
                    subscription.Motion = await SubscribeAsync(
                        device,
                        NokiaUuids.MotionSensorAlert,
                        buffer => OnAlert(subscription, TreasureTagAlertKind.Motion, buffer)).ConfigureAwait(false);
                }

                if (!TreasureTagGattListenPolicy.ShouldRetain(
                    profile.Kind,
                    subscription.KeyPress != null,
                    subscription.Motion != null))
                {
                    Program.WriteTrace(address + " treasure-alert subscribe-retry");
                    subscription.Dispose();
                    return;
                }

                _subscriptions[address] = subscription;
                Program.WriteTrace(address + " treasure-alert subscribed");
            }
            catch (Exception exception)
            {
                Program.WriteError(exception);
                subscription.Dispose();
            }

            return;
        }
    }

    private async void OnAlert(Subscription subscription, TreasureTagAlertKind kind, IBuffer buffer)
    {
        try
        {
            var value = ReadByte(buffer);
            if (!TreasureTagAlertPolicy.IsPressed(value))
            {
                return;
            }

            Program.WriteTrace(subscription.Address + " treasure-alert " + kind);
            await _client.SendAsync(
                new TreasureTagAlertNotice(subscription.Address, subscription.Name, kind, value)).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            Program.WriteError(exception);
        }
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
        catch (Exception)
        {
            return Array.Empty<ConnectedDevice>();
        }
    }

    private static async Task WriteKeyPressModeAsync(BluetoothLEDevice device)
    {
        var characteristic = await FindCharacteristicAsync(device, NokiaUuids.PreciousApplication).ConfigureAwait(false);
        if (characteristic == null)
        {
            return;
        }

        var writer = new DataWriter();
        writer.WriteByte(TreasureTagAlertPolicy.KeyPressMode);
        await characteristic.WriteValueAsync(writer.DetachBuffer(), GattWriteOption.WriteWithoutResponse);
    }

    private static async Task<GattCharacteristic?> SubscribeAsync(
        BluetoothLEDevice device,
        Guid characteristicUuid,
        Action<IBuffer> onValue)
    {
        var characteristic = await FindCharacteristicAsync(device, characteristicUuid).ConfigureAwait(false);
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

    private static async Task<GattCharacteristic?> FindCharacteristicAsync(
        BluetoothLEDevice device,
        Guid characteristicUuid)
    {
        var services = await device.GetGattServicesForUuidAsync(NokiaUuids.NokiaConfig, BluetoothCacheMode.Uncached);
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

    private void ReleaseHeldSubscriptions()
    {
        var folder = ApplicationData.Current.LocalFolder.Path;
        foreach (var address in _subscriptions.Keys.ToList())
        {
            if (BluetoothDisconnectHoldStore.Contains(folder, address)
                || BluetoothManualDisconnectStore.Contains(folder, address))
            {
                Detach(address);
                ReleaseSession(address);
                Program.WriteTrace(address + " treasure-alert released");
            }
        }
    }

    private async Task MaintainAsync(string address)
    {
        if (_sessions.ContainsKey(address))
        {
            _sessions[address].MaintainConnection = true;
            return;
        }

        var rawAddress = Convert.ToUInt64(address.Replace(":", string.Empty), 16);
        var device = await BluetoothLEDevice.FromBluetoothAddressAsync(rawAddress);
        if (device == null)
        {
            return;
        }

        try
        {
            var session = await GattSession.FromDeviceIdAsync(device.BluetoothDeviceId);
            if (session == null)
            {
                return;
            }

            session.MaintainConnection = true;
            _sessions[address] = session;
            Program.WriteTrace(address + " treasure-alert maintaining");
        }
        finally
        {
            device.Dispose();
        }
    }

    private void ReleaseSession(string address)
    {
        if (!_sessions.TryGetValue(address, out var session))
        {
            return;
        }

        session.MaintainConnection = false;
        session.Dispose();
        _sessions.Remove(address);
    }

    private void Detach(string address)
    {
        if (!_subscriptions.TryGetValue(address, out var subscription))
        {
            return;
        }

        subscription.Dispose();
        _subscriptions.Remove(address);
    }

    private sealed class Subscription : IDisposable
    {
        private Subscription(string address, string name, BluetoothLEDevice? device, bool isMock)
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

        public BluetoothLEDevice? Device { get; }

        public bool IsMock { get; }

        public GattCharacteristic? KeyPress { get; set; }

        public GattCharacteristic? Motion { get; set; }

        public void Dispose()
        {
            Device?.Dispose();
        }
    }
}
