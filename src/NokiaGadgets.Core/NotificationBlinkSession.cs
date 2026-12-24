namespace NokiaGadgets.Core;

public sealed class NotificationBlinkSession
{
    private readonly HashSet<uint> _active = new();

    public bool IsActive => _active.Count > 0;

    public bool Started(uint notificationId)
    {
        var wasIdle = _active.Count == 0;
        _active.Add(notificationId);
        return wasIdle;
    }

    public bool Ended(uint notificationId)
    {
        if (!_active.Remove(notificationId))
        {
            return false;
        }

        return _active.Count == 0;
    }
}
