namespace NokiaGadgets.Core;

public static class LanguageChangePolicy
{
    public static LanguageApplyAction Resolve(bool isDesktop, string? previousTag, string? nextTag)
    {
        var previous = AppLanguageCatalog.Normalize(previousTag);
        var next = AppLanguageCatalog.Normalize(nextTag);
        if (string.Equals(previous, next, StringComparison.OrdinalIgnoreCase))
        {
            return LanguageApplyAction.None;
        }

        return isDesktop ? LanguageApplyAction.RestartApp : LanguageApplyAction.ShowRestartToast;
    }
}
