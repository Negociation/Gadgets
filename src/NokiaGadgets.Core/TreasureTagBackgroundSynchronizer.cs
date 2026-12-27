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

    private async Task SynchronizeCoreAsync()
    {
        if (!_isEnabled())
        {
            foreach (var name in _transport.GetRegisteredTaskNames().Where(TreasureTagBackgroundTrigger.IsTreasureTagTask))
            {
                _transport.Unregister(name);
            }

            return;
        }

        var devices = await _loadDevices().ConfigureAwait(false);
        var desired = new Dictionary<string, TreasureTagBackgroundTrigger>(StringComparer.Ordinal);
        foreach (var device in devices)
        {
            if (!TreasureTagBackgroundPolicy.CanListen(_folder, device))
            {
                continue;
            }

            foreach (var trigger in TreasureTagBackgroundPolicy.TriggersFor(device))
            {
                desired[trigger.TaskName] = trigger;
            }
        }

        var registered = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in _transport.GetRegisteredTaskNames())
        {
            if (!TreasureTagBackgroundTrigger.IsTreasureTagTask(name))
            {
                continue;
            }

            if (desired.ContainsKey(name))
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

            var missing = TreasureTagBackgroundPolicy.TriggersFor(device)
                .Where(trigger => desired.ContainsKey(trigger.TaskName) && !registered.Contains(trigger.TaskName))
                .ToList();
            if (missing.Count == 0)
            {
                continue;
            }

            if (_retryAfter.TryGetValue(device.BluetoothAddress, out var retryAfter) && _clock.UtcNow < retryAfter)
            {
                continue;
            }

            try
            {
                await RegisterDeviceAsync(device, missing).ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                _retryAfter[device.BluetoothAddress] = _clock.UtcNow + RetryInterval;
                _log(exception);
            }
        }
    }

    private async Task RegisterDeviceAsync(
        ConnectedDevice device,
        IReadOnlyList<TreasureTagBackgroundTrigger> missing)
    {
        using (var connection = await _transport.OpenAsync(device).ConfigureAwait(false))
        {
            if (connection == null)
            {
                // The device is out of range or disconnected. Avoid polling it on every refresh.
                _retryAfter[device.BluetoothAddress] = _clock.UtcNow + TimeSpan.FromSeconds(4);
                return;
            }

            foreach (var trigger in missing)
            {
                if (!await connection.PrepareAsync(trigger).ConfigureAwait(false))
                {
                    _retryAfter[device.BluetoothAddress] = _clock.UtcNow + RetryInterval;
                    continue;
                }

                if (!await IsStillWantedAsync(trigger).ConfigureAwait(false))
                {
                    return;
                }

                if (!_transport.GetRegisteredTaskNames().Contains(trigger.TaskName))
                {
                    connection.Register(trigger);
                }

                // Deletion or disconnection can happen in another process while registering.
                if (!await IsStillWantedAsync(trigger).ConfigureAwait(false))
                {
                    _transport.Unregister(trigger.TaskName);
                    return;
                }
            }

            if (!_retryAfter.TryGetValue(device.BluetoothAddress, out var retry) || retry <= _clock.UtcNow)
            {
                _retryAfter.Remove(device.BluetoothAddress);
            }
        }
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
