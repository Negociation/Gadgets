using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ChargerNotificationPolicyTests
{
    [Fact]
    public void Led_on_and_allowed_app_blinks_even_when_the_ble_session_looks_idle()
    {
        Assert.True(ChargerNotificationPolicy.ShouldBlink(
            ledEnabled: true,
            appId: "Microsoft.Outlook_8wekyb3d8bbwe!App",
            excludedAppIds: Array.Empty<string>()));
    }

    [Fact]
    public void Excluded_app_does_not_blink_the_charger()
    {
        Assert.False(ChargerNotificationPolicy.ShouldBlink(
            ledEnabled: true,
            appId: "Microsoft.Outlook_8wekyb3d8bbwe!App",
            excludedAppIds: new[] { "Microsoft.Outlook_8wekyb3d8bbwe!App" }));
    }

    [Fact]
    public void Led_off_does_not_blink()
    {
        Assert.False(ChargerNotificationPolicy.ShouldBlink(
            ledEnabled: false,
            appId: "Microsoft.Outlook_8wekyb3d8bbwe!App",
            excludedAppIds: Array.Empty<string>()));
    }

    [Fact]
    public void Own_nokia_gadgets_toast_does_not_blink_the_charger()
    {
        Assert.False(ChargerNotificationPolicy.ShouldBlink(
            ledEnabled: true,
            appId: "NokiaGadgets.Uwp_x0pjpdht0k6c4!App",
            excludedAppIds: Array.Empty<string>()));
    }
}
