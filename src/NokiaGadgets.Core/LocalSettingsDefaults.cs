namespace NokiaGadgets.Core;

public static class LocalSettingsDefaults
{
    public static IReadOnlyDictionary<string, object> Values { get; } = new Dictionary<string, object>
    {
        { LocalSettingsConstants.RunInBackgroundEnabled, BackgroundExecutionPreference.DefaultEnabled },
        { LocalSettingsConstants.AutoWizardEnabled, AutoWizardPreference.DefaultEnabled },
        { LocalSettingsConstants.TileLocationPreviewEnabled, true },
        { LocalSettingsConstants.AppLanguageOverride, string.Empty }
    };
}
