namespace NokiaGadgets.Core;

public sealed class AppLanguageOption
{
    public AppLanguageOption(string tag, string displayName)
    {
        Tag = tag ?? string.Empty;
        DisplayName = displayName ?? string.Empty;
    }

    public string Tag { get; }

    public string DisplayName { get; }
}
