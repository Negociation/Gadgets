namespace NokiaGadgets.Core;

public sealed class ExclusionAppChoice
{
    public ExclusionAppChoice(string appId, string displayName)
    {
        AppId = appId ?? string.Empty;
        DisplayName = displayName ?? string.Empty;
    }

    public string AppId { get; }

    public string DisplayName { get; }
}
