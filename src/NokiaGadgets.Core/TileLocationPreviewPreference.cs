namespace NokiaGadgets.Core;

public static class TileLocationPreviewPreference
{
    public const bool DefaultEnabled = true;

    public static bool IsEnabled(object? storedValue)
    {
        if (storedValue is bool flag)
        {
            return flag;
        }

        if (storedValue is string text && bool.TryParse(text, out var parsed))
        {
            return parsed;
        }

        return DefaultEnabled;
    }
}
