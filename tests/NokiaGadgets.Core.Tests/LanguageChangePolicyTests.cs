using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class LanguageChangePolicyTests
{
    [Fact]
    public void Same_language_does_nothing()
    {
        Assert.Equal(LanguageApplyAction.None, LanguageChangePolicy.Resolve(true, "pt-BR", "pt-BR"));
        Assert.Equal(LanguageApplyAction.None, LanguageChangePolicy.Resolve(false, "", null));
    }

    [Fact]
    public void Desktop_restarts_the_app_to_apply_the_new_language()
    {
        Assert.Equal(
            LanguageApplyAction.RestartApp,
            LanguageChangePolicy.Resolve(isDesktop: true, previousTag: "pt-BR", nextTag: "en-US"));
    }

    [Fact]
    public void Mobile_only_shows_a_restart_toast()
    {
        Assert.Equal(
            LanguageApplyAction.ShowRestartToast,
            LanguageChangePolicy.Resolve(isDesktop: false, previousTag: "pt-BR", nextTag: "en-US"));
    }

    [Fact]
    public void Local_settings_key_matches_the_unison_style_constant()
    {
        Assert.Equal("AppLanguageOverride", LocalSettingsConstants.AppLanguageOverride);
        Assert.Equal("app-language.txt", LocalSettingsConstants.AppLanguageFileName);
    }
}
