using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ChargerNotificationPolicyIgnoredTests
{
    [Fact]
    public void Excluded_app_counts_as_ignored_when_the_charger_would_otherwise_blink()
    {
        Assert.True(ChargerNotificationPolicy.ShouldCountIgnored(
            ledEnabled: true,
            appId: "Anysphere.Cursor",
            excludedAppIds: new[] { "Anysphere.Cursor" }));
    }

    [Fact]
    public void Allowed_or_own_app_does_not_count_as_ignored()
    {
        Assert.False(ChargerNotificationPolicy.ShouldCountIgnored(
            ledEnabled: true,
            appId: "Anysphere.Cursor",
            excludedAppIds: Array.Empty<string>()));
        Assert.False(ChargerNotificationPolicy.ShouldCountIgnored(
            ledEnabled: true,
            appId: "NokiaGadgets.Uwp_x0pjpdht0k6c4!App",
            excludedAppIds: new[] { "NokiaGadgets.Uwp_x0pjpdht0k6c4!App" }));
        Assert.False(ChargerNotificationPolicy.ShouldCountIgnored(
            ledEnabled: false,
            appId: "Anysphere.Cursor",
            excludedAppIds: new[] { "Anysphere.Cursor" }));
    }
}
