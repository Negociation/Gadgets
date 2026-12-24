namespace NokiaGadgets.Core;

public sealed class WindowsNotificationSnapshotNotice
{
    public WindowsNotificationSnapshotNotice(IReadOnlyList<string>? visibleAppIds)
    {
        VisibleAppIds = (visibleAppIds ?? Array.Empty<string>())
            .Where(appId => !string.IsNullOrWhiteSpace(appId))
            .Select(appId => appId.Trim())
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public IReadOnlyList<string> VisibleAppIds { get; }
}
