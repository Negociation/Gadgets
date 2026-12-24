using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagPlaySoundTests
{
    [Theory]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.Valora)]
    public void Find_uses_play_sound_as_a_toggle_and_hides_the_standalone_stop_button(AccessoryKind kind)
    {
        Assert.True(TreasureTagFindChrome.ShowsPlaySound(kind));
        Assert.True(TreasureTagFindChrome.PlaySoundIsToggle(kind));
        Assert.False(TreasureTagFindChrome.ShowsStandaloneAlertButtons(kind));
        Assert.True(TreasureTagPlaySoundChrome.FindLoopsUntilStopped);
        Assert.Equal(TimeSpan.FromSeconds(3), TreasureTagPlaySoundChrome.OverviewDuration);
        Assert.Equal(TimeSpan.FromSeconds(3), TreasureTagPlaySoundChrome.FindLoopInterval);
        Assert.Equal((byte)1, TreasureTagPlaySoundChrome.PlayLevel);
        Assert.Equal((byte)0, TreasureTagPlaySoundChrome.StopLevel);
        Assert.Equal("\uEC4F", TreasureTagPlaySoundChrome.Glyph);
        Assert.Equal(UiStringKeys.DevicePlaySound, TreasureTagPlaySoundChrome.ButtonTitleKey(isPlaying: false));
        Assert.Equal(UiStringKeys.DevicePlayingSound, TreasureTagPlaySoundChrome.ButtonTitleKey(isPlaying: true));
        Assert.True(TreasureTagPlaySoundChrome.UpdatesTitleBeforeGattResponse);
    }

    [Fact]
    public void Overview_play_request_marks_playing_before_any_alert_write()
    {
        var session = new TreasureTagPlaySoundSession();

        var start = session.Request(TreasureTagPlaySoundSurface.Overview);

        Assert.True(session.IsPlaying);
        Assert.Equal(TreasureTagPlaySoundSurface.Overview, session.Surface);
        Assert.Equal(TreasureTagPlaySoundCommandKind.StartOverview, start.Kind);
        Assert.Equal(UiStringKeys.DevicePlayingSound, TreasureTagPlaySoundChrome.ButtonTitleKey(session.IsPlaying));
    }

    [Fact]
    public void Connect_and_disconnect_buttons_use_the_mdl2_bluetooth_glyph()
    {
        Assert.Equal("\uE702", DeviceActionChrome.ConnectGlyph);
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTagMini)]
    [InlineData(AccessoryKind.Bh121)]
    public void Devices_without_play_sound_keep_catalog_alert_buttons(AccessoryKind kind)
    {
        Assert.False(TreasureTagFindChrome.ShowsPlaySound(kind));
        Assert.False(TreasureTagFindChrome.PlaySoundIsToggle(kind));
        Assert.True(TreasureTagFindChrome.ShowsStandaloneAlertButtons(kind));
    }

    [Fact]
    public void Overview_play_writes_mild_alert_then_stops_after_three_seconds()
    {
        var session = new TreasureTagPlaySoundSession();

        var start = session.Request(TreasureTagPlaySoundSurface.Overview);

        Assert.True(session.IsPlaying);
        Assert.Equal(TreasureTagPlaySoundCommandKind.StartOverview, start.Kind);
        Assert.Equal(TreasureTagPlaySoundChrome.PlayLevel, start.WriteLevel);
        Assert.Equal(TreasureTagPlaySoundChrome.OverviewDuration, start.TimerInterval);

        var timeout = session.OnOverviewTimeout();

        Assert.False(session.IsPlaying);
        Assert.Equal(TreasureTagPlaySoundCommandKind.Stop, timeout.Kind);
        Assert.Equal(TreasureTagPlaySoundChrome.StopLevel, timeout.WriteLevel);
    }

    [Fact]
    public void Overview_play_tap_again_stops_before_the_timeout()
    {
        var session = new TreasureTagPlaySoundSession();
        session.Request(TreasureTagPlaySoundSurface.Overview);

        var stop = session.Request(TreasureTagPlaySoundSurface.Overview);

        Assert.False(session.IsPlaying);
        Assert.Equal(TreasureTagPlaySoundCommandKind.Stop, stop.Kind);
        Assert.Equal(TreasureTagPlaySoundChrome.StopLevel, stop.WriteLevel);
        Assert.Equal(TreasureTagPlaySoundCommandKind.None, session.OnOverviewTimeout().Kind);
    }

    [Fact]
    public void Find_play_starts_a_loop_and_the_same_button_stops_it()
    {
        var session = new TreasureTagPlaySoundSession();

        var start = session.Request(TreasureTagPlaySoundSurface.Find);

        Assert.True(session.IsPlaying);
        Assert.Equal(TreasureTagPlaySoundCommandKind.StartFindLoop, start.Kind);
        Assert.Equal(TreasureTagPlaySoundChrome.PlayLevel, start.WriteLevel);
        Assert.Equal(TreasureTagPlaySoundChrome.FindLoopInterval, start.TimerInterval);

        var loop = session.OnFindLoopTick();

        Assert.True(session.IsPlaying);
        Assert.Equal(TreasureTagPlaySoundCommandKind.RepeatFindLoop, loop.Kind);
        Assert.Equal(TreasureTagPlaySoundChrome.PlayLevel, loop.WriteLevel);

        var stop = session.Request(TreasureTagPlaySoundSurface.Find);

        Assert.False(session.IsPlaying);
        Assert.Equal(TreasureTagPlaySoundCommandKind.Stop, stop.Kind);
        Assert.Equal(TreasureTagPlaySoundChrome.StopLevel, stop.WriteLevel);
        Assert.Equal(TreasureTagPlaySoundCommandKind.None, session.OnFindLoopTick().Kind);
    }

    [Fact]
    public void Leaving_the_page_stops_a_running_alert()
    {
        var session = new TreasureTagPlaySoundSession();
        session.Request(TreasureTagPlaySoundSurface.Find);

        var leave = session.StopIfPlaying();

        Assert.False(session.IsPlaying);
        Assert.Equal(TreasureTagPlaySoundCommandKind.Stop, leave.Kind);
        Assert.Equal(TreasureTagPlaySoundChrome.StopLevel, leave.WriteLevel);
        Assert.Equal(TreasureTagPlaySoundCommandKind.None, session.StopIfPlaying().Kind);
    }
}
