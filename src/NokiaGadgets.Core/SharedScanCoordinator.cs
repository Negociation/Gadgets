using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class SharedScanCoordinator
{
    private readonly object _gate = new();
    private Scan? _active;

    public Task<IReadOnlyList<ConnectedDevice>> RunAsync(
        string key,
        Func<Task<IReadOnlyList<ConnectedDevice>>> scan)
    {
        return RunAsync(key, _ => scan(), null);
    }

    public async Task<IReadOnlyList<ConnectedDevice>> RunAsync(
        string key,
        Func<Func<IReadOnlyList<ConnectedDevice>, Task>, Task<IReadOnlyList<ConnectedDevice>>> scan,
        Func<IReadOnlyList<ConnectedDevice>, Task>? discovered)
    {
        Scan current;
        var start = false;
        IReadOnlyList<ConnectedDevice>? replay = null;
        lock (_gate)
        {
            if (_active != null && !_active.Finished && string.Equals(_active.Key, key, StringComparison.Ordinal))
            {
                current = _active;
                if (discovered != null)
                {
                    current.Subscribers.Add(discovered);
                    replay = current.Discovered;
                }
            }
            else
            {
                var previous = _active;
                current = new Scan(key);
                if (discovered != null)
                {
                    current.Subscribers.Add(discovered);
                }

                _active = current;
                start = true;
                current.Previous = previous;
            }
        }

        if (start)
        {
            _ = ExecuteAsync(current, scan);
        }
        else if (replay != null && discovered != null)
        {
            await NotifyAsync(discovered, replay).ConfigureAwait(false);
        }

        return await current.Completion.Task.ConfigureAwait(false);
    }

    private async Task ExecuteAsync(
        Scan current,
        Func<Func<IReadOnlyList<ConnectedDevice>, Task>, Task<IReadOnlyList<ConnectedDevice>>> scan)
    {
        try
        {
            if (current.Previous != null)
            {
                try
                {
                    await current.Previous.Completion.Task.ConfigureAwait(false);
                }
                catch (Exception)
                {
                    // The previous scan reports its own failure to its callers.
                }
            }

            var result = await Task.Run(() => scan(devices => PublishAsync(current, devices))).ConfigureAwait(false);
            Finish(current);
            current.Completion.TrySetResult(result);
        }
        catch (Exception exception)
        {
            Finish(current);
            current.Completion.TrySetException(exception);
        }
    }

    private async Task PublishAsync(Scan current, IReadOnlyList<ConnectedDevice> devices)
    {
        Func<IReadOnlyList<ConnectedDevice>, Task>[] subscribers;
        lock (_gate)
        {
            current.Discovered = devices;
            subscribers = current.Subscribers.ToArray();
        }

        foreach (var subscriber in subscribers)
        {
            await NotifyAsync(subscriber, devices).ConfigureAwait(false);
        }
    }

    private static async Task NotifyAsync(
        Func<IReadOnlyList<ConnectedDevice>, Task> subscriber,
        IReadOnlyList<ConnectedDevice> devices)
    {
        await subscriber(devices).ConfigureAwait(false);
    }

    private void Finish(Scan current)
    {
        lock (_gate)
        {
            current.Finished = true;
            if (ReferenceEquals(_active, current))
            {
                _active = null;
            }
        }
    }

    private sealed class Scan
    {
        public Scan(string key)
        {
            Key = key;
        }

        public string Key { get; }
        public TaskCompletionSource<IReadOnlyList<ConnectedDevice>> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
        public List<Func<IReadOnlyList<ConnectedDevice>, Task>> Subscribers { get; } = new();
        public IReadOnlyList<ConnectedDevice>? Discovered { get; set; }
        public Scan? Previous { get; set; }
        public bool Finished { get; set; }
    }
}
