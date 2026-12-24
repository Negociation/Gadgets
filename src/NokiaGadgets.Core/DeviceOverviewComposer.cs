namespace NokiaGadgets.Core;

public sealed class DeviceOverviewItem
{
    public DeviceOverviewItem(
        DeviceOption? option,
        DeviceExtraSection? extraSection,
        DeviceNotificationOption? notificationOption = null,
        string? categoryTitle = null,
        bool isRelatedSupport = false)
    {
        Option = option;
        ExtraSection = extraSection;
        NotificationOption = notificationOption;
        CategoryTitle = categoryTitle;
        IsRelatedSupport = isRelatedSupport;
    }

    public DeviceOption? Option { get; }

    public DeviceExtraSection? ExtraSection { get; }

    public DeviceNotificationOption? NotificationOption { get; }

    public string? CategoryTitle { get; }

    public bool IsRelatedSupport { get; }
}

public static class DeviceOverviewComposer
{
    public static IReadOnlyList<DeviceOverviewItem> Compose(
        IReadOnlyList<DeviceOption> options,
        IReadOnlyList<DeviceExtraSection> extraSections,
        IReadOnlyList<DeviceNotificationOption>? notificationOptions = null)
    {
        var items = new List<DeviceOverviewItem>();
        foreach (var option in options)
        {
            items.Add(new DeviceOverviewItem(option, null));
            foreach (var extraSection in extraSections)
            {
                if (extraSection.IsVisible
                    && string.Equals(extraSection.InsertAfterOptionId, option.Id, StringComparison.Ordinal))
                {
                    items.Add(new DeviceOverviewItem(null, extraSection));
                }
            }
        }

        var notifications = notificationOptions ?? Array.Empty<DeviceNotificationOption>();
        if (notifications.Count > 0)
        {
            items.Add(new DeviceOverviewItem(null, null, null, DeviceNotificationCatalog.CategoryTitle));
            foreach (var notification in notifications)
            {
                items.Add(new DeviceOverviewItem(null, null, notification));
            }
        }

        items.Add(new DeviceOverviewItem(null, null, null, DeviceRelatedSupportCatalog.CategoryTitleKey));
        items.Add(new DeviceOverviewItem(null, null, null, null, isRelatedSupport: true));
        return items;
    }
}
