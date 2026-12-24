using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceNotificationChoiceTests
{
    [Fact]
    public void Combo_selection_is_saved_even_when_the_bound_choice_is_still_stale()
    {
        var choice = DeviceNotificationChoice.ResolveSavedChoice(
            selectedChoice: DeviceNotificationCatalog.ShowNotificationChoice,
            boundChoice: DeviceNotificationCatalog.NoActionChoice);

        Assert.Equal(DeviceNotificationCatalog.ShowNotificationChoice, choice);
    }

    [Fact]
    public void Missing_combo_selection_falls_back_to_the_bound_choice()
    {
        var choice = DeviceNotificationChoice.ResolveSavedChoice(
            selectedChoice: " ",
            boundChoice: DeviceNotificationCatalog.ShowNotificationChoice);

        Assert.Equal(DeviceNotificationCatalog.ShowNotificationChoice, choice);
    }

    [Fact]
    public void Combo_box_selected_item_is_saved_even_when_the_event_payload_is_empty()
    {
        var choice = DeviceNotificationChoice.ResolveSavedChoice(
            selectedChoice: null,
            comboChoice: DeviceNotificationCatalog.ShowNotificationChoice,
            boundChoice: DeviceNotificationCatalog.NoActionChoice);

        Assert.Equal(DeviceNotificationCatalog.ShowNotificationChoice, choice);
    }

    [Fact]
    public void Stored_show_notification_is_restored_when_the_page_loads_again()
    {
        var choices = new[]
        {
            DeviceNotificationCatalog.NoActionChoice,
            DeviceNotificationCatalog.ShowNotificationChoice
        };

        Assert.Equal(
            DeviceNotificationCatalog.ShowNotificationChoice,
            DeviceNotificationChoice.ResolveDisplayedChoice(
                DeviceNotificationCatalog.ShowNotificationChoice,
                choices));
    }

    [Fact]
    public void Unknown_or_missing_stored_choice_falls_back_to_no_action()
    {
        var choices = new[]
        {
            DeviceNotificationCatalog.NoActionChoice,
            DeviceNotificationCatalog.ShowNotificationChoice
        };

        Assert.Equal(
            DeviceNotificationCatalog.NoActionChoice,
            DeviceNotificationChoice.ResolveDisplayedChoice(null, choices));
        Assert.Equal(
            DeviceNotificationCatalog.NoActionChoice,
            DeviceNotificationChoice.ResolveDisplayedChoice("outra", choices));
    }

    [Fact]
    public void Notification_settings_file_keeps_show_notification_after_reload()
    {
        var key = DeviceNotificationSettingsKey.For("60:F4:3A:B4:9A:6F", DeviceNotificationCatalog.ConnectOptionId);
        var encoded = DeviceNotificationSettingsCodec.Encode(new Dictionary<string, string>
        {
            [key] = DeviceNotificationCatalog.ShowNotificationChoice
        });

        var decoded = DeviceNotificationSettingsCodec.Decode(encoded);

        Assert.Equal(DeviceNotificationCatalog.ShowNotificationChoice, decoded[key]);
    }

    [Fact]
    public void Reopening_the_page_must_not_save_the_default_combo_over_show_notification()
    {
        Assert.False(DeviceNotificationChoice.ShouldSaveChoice(
            selectedChoice: DeviceNotificationCatalog.NoActionChoice,
            storedChoice: DeviceNotificationCatalog.ShowNotificationChoice,
            isUserChange: false));
        Assert.True(DeviceNotificationChoice.ShouldSaveChoice(
            selectedChoice: DeviceNotificationCatalog.ShowNotificationChoice,
            storedChoice: DeviceNotificationCatalog.NoActionChoice,
            isUserChange: true));
    }
}
