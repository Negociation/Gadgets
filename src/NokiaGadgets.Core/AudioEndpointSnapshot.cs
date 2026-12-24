namespace NokiaGadgets.Core;

public sealed class AudioEndpointSnapshot
{
    public AudioEndpointSnapshot(string id, string name, bool isRender, bool isEnabled)
    {
        Id = id ?? string.Empty;
        Name = name ?? string.Empty;
        IsRender = isRender;
        IsEnabled = isEnabled;
    }

    public string Id { get; }

    public string Name { get; }

    public bool IsRender { get; }

    public bool IsEnabled { get; }
}
