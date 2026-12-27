using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public interface ITreasureTagBackgroundTransport
{
    IReadOnlyList<string> GetRegisteredTaskNames();

    void Unregister(string taskName);

    Task<ITreasureTagBackgroundConnection?> OpenAsync(ConnectedDevice device);
}

public interface ITreasureTagBackgroundConnection : IDisposable
{
    Task<bool> PrepareAsync(TreasureTagBackgroundTrigger trigger);

    void Register(TreasureTagBackgroundTrigger trigger);
}

public interface ITreasureTagConnectionTransport : ITreasureTagBackgroundTransport
{
}

public enum TreasureTagAccess
{
    Allowed,
    Denied,
    Unavailable
}

public interface ITreasureTagAccessConnection
{
    Task<TreasureTagAccess> RequestAccessAsync();
}

public interface ITreasureTagConnectionRegistration
{
    Task RegisterConnectionAsync(string taskName);

    void UnregisterConnection(string taskName);
}

public sealed class TreasureTagBackgroundSynchronizer
{
    public static readonly TimeSpan RetryInterval = TimeSpan.FromSeconds(30);

    private readonly ITreasureTagBackgroundTransport _transport;
    private readonly string _folder;
    private readonly Func<bool> _isEnabled;
    private readonly Func<Task<IReadOnlyList<ConnectedDevice>>> _loadDevices;
    private readonly ITreasureTagAlertClock _clock;
    private readonly Action<Exception> _log;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private readonly Dictionary<string, DateTimeOffset> _retryAfter =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly HashSet<string> _restorePending =
        new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, DateTimeOffset> _connectionRetryAfter =
        new(StringComparer.OrdinalIgnoreCase);

    public TreasureTagBackgroundSynchronizer(
        ITreasureTagBackgroundTransport transport,
        string folder,
        Func<bool> isEnabled,
        Func<Task<IReadOnlyList<ConnectedDevice>>> loadDevices,
        ITreasureTagAlertClock clock,
        Action<Exception> log)
    {
        _transport = transport ?? throw new ArgumentNullException(nameof(transport));
        _folder = folder ?? throw new ArgumentNullException(nameof(folder));
        _isEnabled = isEnabled ?? throw new ArgumentNullException(nameof(isEnabled));
        _loadDevices = loadDevices ?? throw new ArgumentNullException(nameof(loadDevices));
        _clock = clock ?? throw new ArgumentNullException(nameof(clock));
        _log = log ?? throw new ArgumentNullException(nameof(log));
    }

    public async Task SynchronizeAsync()
    {
        if (!await _gate.WaitAsync(0).ConfigureAwait(false))
        {
            return;
        }

        try
        {
            await SynchronizeCoreAsync().ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task SynchronizeForegroundAsync()
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            _retryAfter.Clear();
            _connectionRetryAfter.Clear();
            await SynchronizeCoreAsync().ConfigureAwait(false);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task RestoreAfterConnectionAsync(string address)
    {
        await _gate.WaitAsync().ConfigureAwait(false);
        try
        {
            if (!_isEnabled())
            {
                return;
            }

            var devices = await _loadDevices().ConfigureAwait(false);
            var device = TreasureTagBackgroundPolicy.FindDevice(devices, address);
            if (device == null || !TreasureTagBackgroundPolicy.CanListen(_folder, device))
            {
                return;
            }

            _restorePending.Add(device.BluetoothAddress);
            _retryAfter.Remove(device.BluetoothAddress);
            _explicitRestoreAddress = device.BluetoothAddress;
            await SynchronizeCoreAsync().ConfigureAwait(false);
        }
        finally
        {
            _explicitRestoreAddress = null;
            _gate.Release();
        }
    }

    private async Task SynchronizeCoreAsync()
    {
        if (!_isEnabled())
        {
            foreach (var name in _transport.GetRegisteredTaskNames().Where(TreasureTagBackgroundTrigger.IsTreasureTagTask))
            {
                _transport.Unregister(name);
            }

            _restorePending.Clear();
            return;
        }

        var devices = await _loadDevices().ConfigureAwait(false);
        var desired = new Dictionary<string, TreasureTagBackgroundTrigger>(StringComparer.Ordinal);
        var connectionTasks = new HashSet<string>(StringComparer.Ordinal);
        foreach (var device in devices)
        {
            if (!TreasureTagBackgroundPolicy.CanListen(_folder, device))
            {
                continue;
            }

            var triggers = TreasureTagBackgroundPolicy.TriggersFor(device);
            foreach (var trigger in triggers)
            {
                desired[trigger.TaskName] = trigger;
            }

            if (triggers.Count > 0 && _transport is ITreasureTagConnectionTransport)
            {
                connectionTasks.Add(TreasureTagBackgroundTrigger.ConnectionNameFor(device.BluetoothAddress));
            }

            if (!device.IsConnected)
            {
                _restorePending.Add(device.BluetoothAddress);
            }
        }

        var registered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in _transport.GetRegisteredTaskNames())
        {
            if (!TreasureTagBackgroundTrigger.IsTreasureTagTask(name))
            {
                continue;
            }

            if (desired.ContainsKey(name) || connectionTasks.Contains(name))
            {
                registered.Add(name);
            }
            else
            {
                _transport.Unregister(name);
            }
        }

        foreach (var device in devices)
        {
            if (!_isEnabled())
            {
                return;
            }

            var triggers = TreasureTagBackgroundPolicy.TriggersFor(device)
                .Where(trigger => desired.ContainsKey(trigger.TaskName))
                .ToList();
            if (triggers.Count == 0)
            {
                continue;
            }

            var restore = _restorePending.Contains(device.BluetoothAddress)
                && (device.IsConnected || string.Equals(
                    _explicitRestoreAddress, device.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
            var work = triggers
                .Where(trigger => restore || !registered.Contains(trigger.TaskName))
                .ToList();
            var connectionTask = TreasureTagBackgroundTrigger.ConnectionNameFor(device.BluetoothAddress);
            var needsConnectionTask = connectionTasks.Contains(connectionTask)
                && !registered.Contains(connectionTask)
                && (!_connectionRetryAfter.TryGetValue(device.BluetoothAddress, out var connectionRetry)
                    || _clock.UtcNow >= connectionRetry);
            if (work.Count == 0 && !needsConnectionTask)
            {
                continue;
            }

            if (_retryAfter.TryGetValue(device.BluetoothAddress, out var retryAfter) && _clock.UtcNow < retryAfter)
            {
                continue;
            }

            try
            {
                await RegisterDeviceAsync(
                    device,
                    work,
                    needsConnectionTask ? connectionTask : null).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _retryAfter[device.BluetoothAddress] = _clock.UtcNow + RetryInterval;
                _log(exception);
            }
        }
    }

    private string? _explicitRestoreAddress;

    private async Task RegisterDeviceAsync(
        ConnectedDevice device,
        IReadOnlyList<TreasureTagBackgroundTrigger> work,
        string? connectionTask)
    {
        using (var connection = await _transport.OpenAsync(device).ConfigureAwait(false))
        {
            if (connection == null)
            {
                // The device is out of range or disconnected. Avoid polling it on every refresh.
                _retryAfter[device.BluetoothAddress] = _clock.UtcNow + TimeSpan.FromSeconds(4);
                return;
            }

            if (connection is ITreasureTagAccessConnection access)
            {
                var result = await access.RequestAccessAsync().ConfigureAwait(false);
                if (result == TreasureTagAccess.Denied)
                {
                    throw new UnauthorizedAccessException(
                        "Windows denied access to Treasure Tag " + device.BluetoothAddress + ".");
                }
            }

            System.Runtime.ExceptionServices.ExceptionDispatchInfo? registrationError = null;
            try
            {
                var completed = await RegisterTriggersAsync(device, connection, work).ConfigureAwait(false);
                if (!completed)
                {
                    return;
                }
            }
            catch (Exception exception)
            {
                registrationError = System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception);
            }

            // Keep monitoring reconnections even if Windows rejects a GATT trigger.
            if (connectionTask != null && connection is ITreasureTagConnectionRegistration registration)
            {
                await RegisterConnectionAsync(device, connectionTask, registration).ConfigureAwait(false);
            }

            registrationError?.Throw();

            if (!_retryAfter.TryGetValue(device.BluetoothAddress, out var retry) || retry <= _clock.UtcNow)
            {
                _retryAfter.Remove(device.BluetoothAddress);
            }
        }
    }

    private async Task<bool> RegisterTriggersAsync(
        ConnectedDevice device,
        ITreasureTagBackgroundConnection connection,
        IReadOnlyList<TreasureTagBackgroundTrigger> work)
    {
        var failed = false;
        foreach (var trigger in work)
        {
            if (!await connection.PrepareAsync(trigger).ConfigureAwait(false))
            {
                failed = true;
                _retryAfter[device.BluetoothAddress] = _clock.UtcNow + RetryInterval;
                continue;
            }

            if (!await IsStillWantedAsync(trigger).ConfigureAwait(false))
            {
                return false;
            }

            if (!_transport.GetRegisteredTaskNames().Contains(trigger.TaskName))
            {
                connection.Register(trigger);
            }

            // Deletion or disconnection can happen in another process while registering.
            if (!await IsStillWantedAsync(trigger).ConfigureAwait(false))
            {
                _transport.Unregister(trigger.TaskName);
                return false;
            }
        }

        if (!failed && work.Count > 0)
        {
            _restorePending.Remove(device.BluetoothAddress);
        }

        return true;
    }

    private async Task RegisterConnectionAsync(
        ConnectedDevice device,
        string connectionTask,
        ITreasureTagConnectionRegistration registration)
    {
        try
        {
            if (!await IsConnectionWantedAsync(device.BluetoothAddress).ConfigureAwait(false))
            {
                return;
            }

            await registration.RegisterConnectionAsync(connectionTask).ConfigureAwait(false);
            if (!await IsConnectionWantedAsync(device.BluetoothAddress).ConfigureAwait(false))
            {
                registration.UnregisterConnection(connectionTask);
            }

            _connectionRetryAfter.Remove(device.BluetoothAddress);
        }
        catch (Exception exception)
        {
            // Button notifications remain registered if Windows cannot monitor reconnections.
            _connectionRetryAfter[device.BluetoothAddress] = _clock.UtcNow + ConnectionRetryInterval;
            _log(exception);
        }
    }

    private static readonly TimeSpan ConnectionRetryInterval = TimeSpan.FromMinutes(5);

    private async Task<bool> IsConnectionWantedAsync(string address)
    {
        if (!_isEnabled())
        {
            return false;
        }

        var devices = await _loadDevices().ConfigureAwait(false);
        var device = TreasureTagBackgroundPolicy.FindDevice(devices, address);
        return device != null
            && TreasureTagBackgroundPolicy.CanListen(_folder, device)
            && TreasureTagBackgroundPolicy.TriggersFor(device).Count > 0;
    }

    private async Task<bool> IsStillWantedAsync(TreasureTagBackgroundTrigger trigger)
    {
        if (!_isEnabled())
        {
            return false;
        }

        var devices = await _loadDevices().ConfigureAwait(false);
        var device = TreasureTagBackgroundPolicy.FindDevice(devices, trigger.Address);
        return device != null
            && TreasureTagBackgroundPolicy.CanListen(_folder, device)
            && TreasureTagBackgroundPolicy.TriggersFor(device)
                .Any(current => current.TaskName == trigger.TaskName);
    }
}
