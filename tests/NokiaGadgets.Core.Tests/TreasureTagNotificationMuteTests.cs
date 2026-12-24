using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagNotificationMuteTests
{
    [Fact]
    public void Windows_notification_alert_is_silenced_by_quiet_zone_quiet_time_or_focus()
    {
        var noon = new DateTime(2026, 12, 24, 12, 0, 0);
        var night = new DateTime(2026, 12, 24, 23, 0, 0);
        var start = new TimeSpan(22, 0, 0);
        var end = new TimeSpan(7, 0, 0);

        Assert.True(TreasureTagNotificationMute.ShouldSilence(
            quietZoneEnabled: true,
            currentSsid: "Casa",
            markedSsids: new[] { "Casa" },
            quietTimeEnabled: false,
            now: noon,
            quietTimeStart: start,
            quietTimeEnd: end,
            considerFocus: false,
            focusActive: false));
        Assert.True(TreasureTagNotificationMute.ShouldSilence(
            quietZoneEnabled: false,
            currentSsid: null,
            markedSsids: Array.Empty<string>(),
            quietTimeEnabled: true,
            now: night,
            quietTimeStart: start,
            quietTimeEnd: end,
            considerFocus: false,
            focusActive: false));
        Assert.True(TreasureTagNotificationMute.ShouldSilence(
            quietZoneEnabled: false,
            currentSsid: null,
            markedSsids: Array.Empty<string>(),
            quietTimeEnabled: false,
            now: noon,
            quietTimeStart: start,
            quietTimeEnd: end,
            considerFocus: true,
            focusActive: true));
        Assert.False(TreasureTagNotificationMute.ShouldSilence(
            quietZoneEnabled: false,
            currentSsid: null,
            markedSsids: Array.Empty<string>(),
            quietTimeEnabled: false,
            now: noon,
            quietTimeStart: start,
            quietTimeEnd: end,
            considerFocus: true,
            focusActive: false));
    }
}
