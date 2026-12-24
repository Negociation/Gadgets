namespace NokiaGadgets.Core;

public sealed class NotificationPresenceChange
{
    public NotificationPresenceChange(IReadOnlyList<uint> started, IReadOnlyList<uint> ended)
    {
        Started = started;
        Ended = ended;
    }

    public IReadOnlyList<uint> Started { get; }

    public IReadOnlyList<uint> Ended { get; }
}

public sealed class NotificationPresenceTracker
{
    private readonly HashSet<uint> _seen = new();
    private bool _primed;

    public NotificationPresenceChange Observe(IReadOnlyCollection<uint>? currentIds)
    {
        var current = new HashSet<uint>(currentIds ?? Array.Empty<uint>());
        if (!_primed)
        {
            _seen.Clear();
            foreach (var id in current)
            {
                _seen.Add(id);
            }

            _primed = true;
            return new NotificationPresenceChange(Array.Empty<uint>(), Array.Empty<uint>());
        }

        var started = current.Where(id => !_seen.Contains(id)).OrderBy(id => id).ToList();
        var ended = _seen.Where(id => !current.Contains(id)).OrderBy(id => id).ToList();
        _seen.Clear();
        foreach (var id in current)
        {
            _seen.Add(id);
        }

        return new NotificationPresenceChange(started, ended);
    }
}
