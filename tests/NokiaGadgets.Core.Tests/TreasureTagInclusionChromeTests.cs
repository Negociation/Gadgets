using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagInclusionChromeTests
{
    [Fact]
    public void App_toggles_stay_locked_and_off_while_the_tag_alert_master_is_off()
    {
        Assert.False(TreasureTagInclusionChrome.CanEditApps(alertEnabled: false));
        Assert.False(TreasureTagInclusionChrome.DisplayedAlert(alertEnabled: false, included: true));
        Assert.False(TreasureTagInclusionChrome.DisplayedAlert(alertEnabled: false, included: false));
        Assert.Equal(UiStringKeys.DeviceInclusionDisabledHelp, TreasureTagInclusionChrome.HelpKey(alertEnabled: false));
    }

    [Fact]
    public void App_toggles_follow_the_saved_inclusions_when_the_tag_alert_master_is_on()
    {
        Assert.True(TreasureTagInclusionChrome.CanEditApps(alertEnabled: true));
        Assert.True(TreasureTagInclusionChrome.DisplayedAlert(alertEnabled: true, included: true));
        Assert.False(TreasureTagInclusionChrome.DisplayedAlert(alertEnabled: true, included: false));
        Assert.Equal(UiStringKeys.DeviceInclusionHelp, TreasureTagInclusionChrome.HelpKey(alertEnabled: true));
    }
}
