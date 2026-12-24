using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceNotificationToggleTests
{
    [Fact]
    public void Led_toggle_is_saved_as_soon_as_the_user_turns_it_on()
    {
        Assert.Equal("1", DeviceNotificationToggle.StoredValue(isOn: true));
        Assert.True(DeviceNotificationToggle.ShouldPersist(
            optionId: DeviceNotificationCatalog.LedOptionId,
            storedValue: "0",
            nextValue: "1"));
    }

    [Fact]
    public void Led_toggle_stays_on_after_reload_when_the_file_has_the_saved_value()
    {
        var key = DeviceNotificationSettingsKey.For("5C:31:3E:3B:95:9D", DeviceNotificationCatalog.LedOptionId);
        var encoded = DeviceNotificationSettingsCodec.Encode(new Dictionary<string, string>
        {
            [key] = DeviceNotificationToggle.StoredValue(isOn: true)
        });

        var decoded = DeviceNotificationSettingsCodec.Decode(encoded);

        Assert.Equal("1", decoded[key]);
        Assert.True(DeviceNotificationToggle.IsOn(decoded[key]));
    }

    [Fact]
    public void Reopening_the_page_must_not_save_the_default_off_toggle_over_a_saved_on_value()
    {
        Assert.False(DeviceNotificationToggle.ShouldPersist(
            optionId: DeviceNotificationCatalog.LedOptionId,
            storedValue: "1",
            nextValue: "0",
            isUserChange: false));
    }
}
