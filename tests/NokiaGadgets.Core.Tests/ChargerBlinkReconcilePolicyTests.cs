using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class ChargerBlinkReconcilePolicyTests
{
    [Fact]
    public void Remaining_allowed_toast_keeps_the_charger_blinking()
    {
        Assert.True(ChargerBlinkReconcilePolicy.ShouldRemainBlinking(
            ledEnabled: true,
            visibleAppIds: new[] { "Anysphere.Cursor" },
            excludedAppIds: Array.Empty<string>()));
        Assert.False(ChargerBlinkReconcilePolicy.ShouldClear(
            ledEnabled: true,
            visibleAppIds: new[] { "Anysphere.Cursor" },
            excludedAppIds: Array.Empty<string>()));
    }

    [Fact]
    public void Empty_action_center_clears_a_latched_notification_blink()
    {
        Assert.False(ChargerBlinkReconcilePolicy.ShouldRemainBlinking(
            ledEnabled: true,
            visibleAppIds: Array.Empty<string>(),
            excludedAppIds: Array.Empty<string>()));
        Assert.True(ChargerBlinkReconcilePolicy.ShouldClear(
            ledEnabled: true,
            visibleAppIds: Array.Empty<string>(),
            excludedAppIds: Array.Empty<string>()));
    }

    [Fact]
    public void Own_app_and_excluded_toasts_do_not_keep_the_blink()
    {
        Assert.True(ChargerBlinkReconcilePolicy.ShouldClear(
            ledEnabled: true,
            visibleAppIds: new[]
            {
                "NokiaGadgets.Uwp_x0pjpdht0k6c4!App",
                "Microsoft.Outlook_8wekyb3d8bbwe!App"
            },
            excludedAppIds: new[] { "Microsoft.Outlook_8wekyb3d8bbwe!App" }));
    }

    [Fact]
    public void Led_off_clears_even_when_toasts_are_still_visible()
    {
        Assert.True(ChargerBlinkReconcilePolicy.ShouldClear(
            ledEnabled: false,
            visibleAppIds: new[] { "Anysphere.Cursor" },
            excludedAppIds: Array.Empty<string>()));
    }
}
