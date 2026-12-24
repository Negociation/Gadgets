namespace NokiaGadgets.Core;

public sealed class LiveTileSnapshot
{
    public LiveTileSnapshot(
        string tileId,
        string displayName,
        string iconUri,
        string backgroundColor,
        string summary,
        bool smallRotates,
        IReadOnlyList<string> smallQueueXml,
        string mediumXml,
        string wideXml,
        string largeXml,
        string arguments)
    {
        TileId = tileId;
        DisplayName = displayName;
        IconUri = iconUri;
        BackgroundColor = backgroundColor;
        Summary = summary;
        SmallRotates = smallRotates;
        SmallQueueXml = smallQueueXml;
        MediumXml = mediumXml;
        WideXml = wideXml;
        LargeXml = largeXml;
        Arguments = arguments;
    }

    public string TileId { get; }

    public string DisplayName { get; }

    public string IconUri { get; }

    public string BackgroundColor { get; }

    public string Summary { get; }

    public bool SmallRotates { get; }

    public IReadOnlyList<string> SmallQueueXml { get; }

    public string MediumXml { get; }

    public string WideXml { get; }

    public string LargeXml { get; }

    public string Arguments { get; }
}
