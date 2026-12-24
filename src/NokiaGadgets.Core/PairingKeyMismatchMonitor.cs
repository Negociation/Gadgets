namespace NokiaGadgets.Core;

public sealed class PairingKeyMismatchMonitor
{
    private static readonly TimeSpan HistoryWindow = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan FlipWindow = TimeSpan.FromSeconds(3);
    private const int MismatchFlipCount = 2;

    private readonly List<ConnectionSample> _events = new List<ConnectionSample>();

    public bool Inspect(bool isConnected, DateTime utcNow)
    {
        _events.Add(new ConnectionSample(utcNow, isConnected));
        if (_events.Count == 1)
        {
            return false;
        }

        var latest = _events[_events.Count - 1].Timestamp;
        for (var index = _events.Count - 2; index >= 0; index--)
        {
            if (latest - _events[index].Timestamp > HistoryWindow)
            {
                _events.RemoveAt(index);
            }
        }

        if (_events[_events.Count - 1].IsConnected)
        {
            return false;
        }

        var flips = 0;
        for (var index = 1; index < _events.Count; index++)
        {
            if (IsSuspectedFlip(_events[index], _events[index - 1]))
            {
                flips++;
            }
        }

        if (flips < MismatchFlipCount)
        {
            return false;
        }

        _events.Clear();
        return true;
    }

    public void Reset()
    {
        _events.Clear();
    }

    private static bool IsSuspectedFlip(ConnectionSample current, ConnectionSample previous)
    {
        return current.IsConnected != previous.IsConnected
            && current.Timestamp - previous.Timestamp < FlipWindow;
    }

    private readonly struct ConnectionSample
    {
        public ConnectionSample(DateTime timestamp, bool isConnected)
        {
            Timestamp = timestamp;
            IsConnected = isConnected;
        }

        public DateTime Timestamp { get; }

        public bool IsConnected { get; }
    }
}
