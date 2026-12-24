using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagNotificationPolicyTests
{
    [Fact]
    public void Tag_stays_silent_until_the_app_is_turned_on_manually()
    {
        Assert.False(TreasureTagNotificationPolicy.ShouldAlert(
            alertEnabled: true,
            appId: "Anysphere.Cursor",
            includedAppIds: Array.Empty<string>()));
        Assert.True(TreasureTagNotificationPolicy.ShouldAlert(
            alertEnabled: true,
            appId: "Anysphere.Cursor",
            includedAppIds: new[] { "Anysphere.Cursor" }));
    }

    [Fact]
    public void Master_toggle_off_or_own_app_does_not_alert_the_tag()
    {
        Assert.False(TreasureTagNotificationPolicy.ShouldAlert(
            alertEnabled: false,
            appId: "Anysphere.Cursor",
            includedAppIds: new[] { "Anysphere.Cursor" }));
        Assert.False(TreasureTagNotificationPolicy.ShouldAlert(
            alertEnabled: true,
            appId: "NokiaGadgets.Uwp_x0pjpdht0k6c4!App",
            includedAppIds: new[] { "NokiaGadgets.Uwp_x0pjpdht0k6c4!App" }));
        Assert.False(TreasureTagNotificationPolicy.ShouldAlert(
            alertEnabled: true,
            appId: " ",
            includedAppIds: new[] { "Anysphere.Cursor" }));
    }
}
