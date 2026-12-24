using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class LocalSettingsDefaultsTests
{
    [Fact]
    public void Defaults_cover_background_wizard_tile_preview_and_language()
    {
        Assert.Equal(BackgroundExecutionPreference.DefaultEnabled, LocalSettingsDefaults.Values[LocalSettingsConstants.RunInBackgroundEnabled]);
        Assert.Equal(AutoWizardPreference.DefaultEnabled, LocalSettingsDefaults.Values[LocalSettingsConstants.AutoWizardEnabled]);
        Assert.Equal(true, LocalSettingsDefaults.Values[LocalSettingsConstants.TileLocationPreviewEnabled]);
        Assert.Equal(string.Empty, LocalSettingsDefaults.Values[LocalSettingsConstants.AppLanguageOverride]);
    }
}
