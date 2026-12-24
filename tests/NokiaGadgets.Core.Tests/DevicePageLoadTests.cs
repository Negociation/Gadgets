using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DevicePageLoadTests
{
    [Fact]
    public void Partial_page_hides_audio_capabilities_until_media_is_ready()
    {
        var pending = DevicePageMediaState.Pending();

        Assert.False(pending.IsReady);
        Assert.True(pending.ShowsProgress);
        Assert.False(pending.ShowsHeroDetails);
        Assert.False(pending.ShowsAudio);
        Assert.False(pending.ShowsMicrophone);
        Assert.False(pending.ShowsInUse);
        Assert.True(pending.ShowsProgress);
    }

    [Fact]
    public void Compact_bar_uses_the_same_progress_flag_as_the_hero_while_media_loads()
    {
        var pending = DevicePageMediaState.Pending();
        var ready = DevicePageMediaState.Ready(AccessoryMediaStatus.None);

        Assert.True(pending.ShowsProgress);
        Assert.False(pending.ShowsHeroDetails);
        Assert.False(ready.ShowsProgress);
        Assert.True(ready.ShowsHeroDetails);
    }

    [Fact]
    public void Ready_page_reveals_hero_details_and_hides_the_spinner()
    {
        var media = new AccessoryMediaStatus(MediaLinkState.ConnectedAndUsed, MediaLinkState.Connected);
        var ready = DevicePageMediaState.Ready(media);

        Assert.True(ready.ShowsHeroDetails);
        Assert.False(ready.ShowsProgress);
    }

    [Fact]
    public void Ready_headset_shows_connected_audio_and_in_use()
    {
        var media = new AccessoryMediaStatus(MediaLinkState.ConnectedAndUsed, MediaLinkState.Connected);
        var ready = DevicePageMediaState.Ready(media);

        Assert.True(ready.IsReady);
        Assert.False(ready.ShowsProgress);
        Assert.True(ready.ShowsAudio);
        Assert.True(ready.ShowsMicrophone);
        Assert.True(ready.ShowsInUse);
        Assert.Equal(1.0, ready.AudioOpacity);
    }

    [Fact]
    public void Ready_speaker_keeps_the_microphone_hidden()
    {
        var media = new AccessoryMediaStatus(MediaLinkState.Available, MediaLinkState.None);
        var ready = DevicePageMediaState.Ready(media);

        Assert.True(ready.ShowsAudio);
        Assert.Equal(0.8, ready.AudioOpacity);
        Assert.False(ready.ShowsMicrophone);
        Assert.False(ready.ShowsInUse);
    }

    [Fact]
    public void Partial_factory_model_already_has_name_connection_and_battery()
    {
        var page = DevicePageFactory.Create(
            "60:F4:3A:B4:9A:6F",
            "EDIFIER W820BT",
            isConnected: true,
            batteryPercent: 80);

        Assert.Equal("EDIFIER W820BT", page.DisplayName);
        Assert.True(page.IsConnected);
        Assert.Equal(80, page.BatteryPercent);
        Assert.Equal("w820bt", page.IconKey);
        Assert.Equal(AccessoryKind.W820Bt, NokiaAccessoryCatalog.Resolve(page.DisplayName).Kind);
    }
}
