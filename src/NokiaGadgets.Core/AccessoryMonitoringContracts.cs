using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public enum MonitoringPlatform
{
    Desktop,
    MobileModern,
    MobileLegacy
}

public static class MonitoringPlatformSelector
{
    public static MonitoringPlatform Select(bool isDesktop, bool modernEnabled)
    {
        if (isDesktop)
        {
            return MonitoringPlatform.Desktop;
        }

        return modernEnabled ? MonitoringPlatform.MobileModern : MonitoringPlatform.MobileLegacy;
    }
}

public sealed class MonitoringPlatformContext
{
    public MonitoringPlatformContext(MonitoringPlatform platform)
    {
        Platform = platform;
    }

    public MonitoringPlatform Platform { get; }
}

public interface IAccessoryChangeTransport
{
    Task SendAsync(AccessoryChangeNotice notice);
}

public interface IAccessoryBatteryReader
{
    Task<int?> ReadBatteryAsync(string bluetoothAddress, bool lowEnergy);
}

public interface IAccessoryDeviceBatteryReader : IAccessoryBatteryReader
{
    Task<SharedGattBatterySnapshot> ReadDeviceBatteryAsync(ConnectedDevice device);

    void ObserveConnections(IReadOnlyList<ConnectedDevice> devices);
}

public interface IAccessoryConnectionRadio
{
    bool UsesDeviceSessions { get; }

    Task ConnectAsync(string bluetoothAddress, bool isLowEnergy);

    Task DisconnectAsync(string bluetoothAddress, bool isLowEnergy);
}

public interface IAccessoryRemovalRadio
{
    Task<bool> IsReportedConnectedAsync(string bluetoothAddress);

    Task DisconnectRemovedDeviceAsync(string bluetoothAddress, bool isLowEnergy);
}

public interface IAccessoryMonitorLifecycle
{
    Task StartAsync(bool requestStartup);

    Task StopAsync();

    Task<bool> SetEnabledAsync(bool enabled);
}

public sealed class AccessoryChangePublisher
{
    private readonly IAccessoryChangeTransport _transport;
    private readonly Dictionary<string, AccessoryChangeNotice> _published = new(StringComparer.OrdinalIgnoreCase);
    private readonly object _gate = new();

    public AccessoryChangePublisher(IAccessoryChangeTransport transport)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
    }

    public bool HasChanged(AccessoryChangeNotice notice)
    {
        lock (_gate)
        {
            return !_published.TryGetValue(notice.BluetoothAddress, out var previous)
                || previous.IsConnected != notice.IsConnected
                || previous.BatteryPercent != notice.BatteryPercent;
        }
    }

    public async Task<bool> PublishAsync(AccessoryChangeNotice notice, bool force = false, Action? beforeSend = null)
    {
        if (notice is null)
        {
            throw new ArgumentNullException(nameof(notice));
        }

        lock (_gate)
        {
            if (!force && !HasChanged(notice))
            {
                return false;
            }

            _published[notice.BluetoothAddress] = notice;
        }

        beforeSend?.Invoke();
        await _transport.SendAsync(notice).ConfigureAwait(false);
        return true;
    }

    public void Forget(string bluetoothAddress)
    {
        lock (_gate)
        {
            _published.Remove(ConnectedDevice.NormalizeAddress(bluetoothAddress));
        }
    }
}
