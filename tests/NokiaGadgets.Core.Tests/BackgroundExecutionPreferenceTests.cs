using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class BackgroundExecutionPreferenceTests
{
    [Fact]
    public void Local_settings_key_matches_the_unison_style_constant()
    {
        Assert.Equal("RunInBackgroundEnabled", LocalSettingsConstants.RunInBackgroundEnabled);
    }

    [Fact]
    public void Missing_value_keeps_background_execution_off()
    {
        Assert.False(BackgroundExecutionPreference.IsEnabled(null));
        Assert.False(BackgroundExecutionPreference.DefaultEnabled);
    }

    [Fact]
    public void Stored_true_turns_background_execution_on()
    {
        Assert.True(BackgroundExecutionPreference.IsEnabled(true));
        Assert.True(BackgroundExecutionPreference.IsEnabled("true"));
    }

    [Fact]
    public void Stored_false_keeps_background_execution_off()
    {
        Assert.False(BackgroundExecutionPreference.IsEnabled(false));
        Assert.False(BackgroundExecutionPreference.IsEnabled("false"));
    }

    [Fact]
    public void Settings_copy_uses_the_requested_toggle_title()
    {
        Assert.Equal("Executar em segundo plano", BackgroundExecutionPreference.Title);
        Assert.Equal(
            "Mantém a extensão desktop escutando os gadgets e o aplicativo dispara as notificações mesmo fechado.",
            BackgroundExecutionPreference.Description);
    }
}
