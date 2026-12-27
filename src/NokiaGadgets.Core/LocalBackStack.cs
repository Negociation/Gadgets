namespace NokiaGadgets.Core;

public sealed class LocalBackStack
{
    private readonly object _gate = new();
    private readonly List<Entry> _entries = new();

    public bool HasHandlers
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count > 0;
            }
        }
    }

    public IDisposable Push(Func<bool> handler)
    {
        if (handler is null)
        {
            throw new ArgumentNullException(nameof(handler));
        }

        var entry = new Entry(this, handler);
        lock (_gate)
        {
            _entries.Add(entry);
        }

        return entry;
    }

    public bool TryHandle()
    {
        Entry[] snapshot;
        lock (_gate)
        {
            snapshot = _entries.ToArray();
        }

        for (var index = snapshot.Length - 1; index >= 0; index--)
        {
            var entry = snapshot[index];
            if (!entry.IsDisposed && entry.Handler())
            {
                return true;
            }
        }

        return false;
    }

    private void Remove(Entry entry)
    {
        lock (_gate)
        {
            _entries.Remove(entry);
        }
    }

    private sealed class Entry : IDisposable
    {
        private readonly LocalBackStack _owner;

        public Entry(LocalBackStack owner, Func<bool> handler)
        {
            _owner = owner;
            Handler = handler;
        }

        public Func<bool> Handler { get; }

        public bool IsDisposed { get; private set; }

        public void Dispose()
        {
            if (IsDisposed)
            {
                return;
            }

            IsDisposed = true;
            _owner.Remove(this);
        }
    }
}
