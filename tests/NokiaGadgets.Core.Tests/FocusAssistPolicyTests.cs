using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class FocusAssistPolicyTests
{
    [Fact]
    public void Toggle_off_ignores_windows_focus_and_quiet_hours()
    {
        Assert.False(FocusAssistPolicy.ShouldSuppress(considerFocus: false, focusActive: true));
        Assert.False(FocusAssistPolicy.ShouldSuppress(considerFocus: false, focusActive: false));
    }

    [Fact]
    public void Toggle_on_suppresses_device_alerts_only_while_focus_is_active()
    {
        Assert.True(FocusAssistPolicy.ShouldSuppress(considerFocus: true, focusActive: true));
        Assert.False(FocusAssistPolicy.ShouldSuppress(considerFocus: true, focusActive: false));
    }

    [Fact]
    public void Stored_focus_file_treats_one_as_active()
    {
        Assert.True(FocusAssistState.IsActive("1"));
        Assert.False(FocusAssistState.IsActive("0"));
        Assert.False(FocusAssistState.IsActive(null));
        Assert.Equal("1", FocusAssistState.Encode(true));
        Assert.Equal("0", FocusAssistState.Encode(false));
    }

    [Fact]
    public void Quiet_hours_profile_is_active_when_windows_is_not_unrestricted()
    {
        Assert.False(FocusAssistState.IsProfileActive("Microsoft.QuietHoursProfile.Unrestricted"));
        Assert.True(FocusAssistState.IsProfileActive("Microsoft.QuietHoursProfile.PriorityOnly"));
        Assert.True(FocusAssistState.IsProfileActive("Microsoft.QuietHoursProfile.AlarmsOnly"));
        Assert.False(FocusAssistState.IsProfileActive(null));
        Assert.False(FocusAssistState.IsProfileActive(""));
    }
}
