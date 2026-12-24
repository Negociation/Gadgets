using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceActionChromeTests
{
    [Fact]
    public void Idle_connect_button_keeps_the_connect_and_disconnect_titles()
    {
        Assert.Equal(UiStringKeys.DeviceConnect, DeviceActionChrome.ButtonTitleKey(isConnected: false, isBusy: false));
        Assert.Equal(UiStringKeys.DeviceDisconnect, DeviceActionChrome.ButtonTitleKey(isConnected: true, isBusy: false));
        Assert.Equal("\uE702", DeviceActionChrome.ConnectGlyph);
    }

    [Fact]
    public void Connect_click_switches_the_title_to_connecting_until_the_request_finishes()
    {
        Assert.Equal(UiStringKeys.DeviceConnecting, DeviceActionChrome.ButtonTitleKey(isConnected: false, isBusy: true));
    }

    [Fact]
    public void Disconnect_click_switches_the_title_to_disconnecting_until_the_request_finishes()
    {
        Assert.Equal(UiStringKeys.DeviceDisconnecting, DeviceActionChrome.ButtonTitleKey(isConnected: true, isBusy: true));
    }
}
