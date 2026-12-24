namespace NokiaGadgets.Core;

public sealed class DeviceOption
{
    public DeviceOption(
        string id,
        string title,
        string description,
        DeviceOptionActionKind actionKind = DeviceOptionActionKind.OpenSection,
        string actionTitle = "")
    {
        Id = id;
        Title = title;
        Description = description;
        ActionKind = actionKind;
        ActionTitle = actionTitle ?? string.Empty;
    }

    public string Id { get; }

    public string Title { get; }

    public string Description { get; }

    public DeviceOptionActionKind ActionKind { get; }

    public string ActionTitle { get; }

    public bool ShowsChevron => ActionKind == DeviceOptionActionKind.OpenSection;
}
