namespace NokiaGadgets.Core;

public sealed class DeviceExtraSection
{
    public DeviceExtraSection(
        string id,
        DeviceExtraSectionKind kind,
        string insertAfterOptionId,
        bool isVisible,
        int? batteryPercent,
        bool isCharging,
        string percentText,
        string statusText,
        string statusGlyph,
        string durationText,
        string durationHelpText)
        : this(
            id,
            kind,
            insertAfterOptionId,
            isVisible,
            batteryPercent,
            isCharging,
            percentText,
            statusText,
            statusGlyph,
            durationText,
            durationHelpText,
            title: string.Empty,
            description: string.Empty,
            launchUri: string.Empty,
            actionGlyph: string.Empty)
    {
    }

    public DeviceExtraSection(
        string id,
        DeviceExtraSectionKind kind,
        string insertAfterOptionId,
        bool isVisible,
        string title,
        string description,
        string launchUri,
        string actionGlyph)
        : this(
            id,
            kind,
            insertAfterOptionId,
            isVisible,
            batteryPercent: null,
            isCharging: false,
            percentText: string.Empty,
            statusText: string.Empty,
            statusGlyph: string.Empty,
            durationText: string.Empty,
            durationHelpText: string.Empty,
            title,
            description,
            launchUri,
            actionGlyph)
    {
    }

    private DeviceExtraSection(
        string id,
        DeviceExtraSectionKind kind,
        string insertAfterOptionId,
        bool isVisible,
        int? batteryPercent,
        bool isCharging,
        string percentText,
        string statusText,
        string statusGlyph,
        string durationText,
        string durationHelpText,
        string title,
        string description,
        string launchUri,
        string actionGlyph)
    {
        Id = id;
        Kind = kind;
        InsertAfterOptionId = insertAfterOptionId;
        IsVisible = isVisible;
        BatteryPercent = batteryPercent;
        IsCharging = isCharging;
        PercentText = percentText;
        StatusText = statusText;
        StatusGlyph = statusGlyph;
        DurationText = durationText;
        DurationHelpText = durationHelpText;
        Title = title;
        Description = description;
        LaunchUri = launchUri;
        ActionGlyph = actionGlyph;
    }

    public string Id { get; }

    public DeviceExtraSectionKind Kind { get; }

    public string InsertAfterOptionId { get; }

    public bool IsVisible { get; }

    public int? BatteryPercent { get; }

    public bool IsCharging { get; }

    public string PercentText { get; }

    public string StatusText { get; }

    public string StatusGlyph { get; }

    public string DurationText { get; }

    public string DurationHelpText { get; }

    public string Title { get; }

    public string Description { get; }

    public string LaunchUri { get; }

    public string ActionGlyph { get; }

    public bool ShowsDuration => !string.IsNullOrWhiteSpace(DurationText);
}
