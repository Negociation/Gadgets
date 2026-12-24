using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class BluetoothRadioOffPolicyTests
{
    [Fact]
    public void Radio_off_suppresses_disconnect_alerts_and_intercepts_connect()
    {
        Assert.True(BluetoothRadioOffPolicy.SuppressesDisconnectAlerts(radioIsOn: false));
        Assert.True(BluetoothRadioOffPolicy.InterceptsConnect(radioIsOn: false));
    }

    [Fact]
    public void Radio_on_keeps_disconnect_alerts_and_connect()
    {
        Assert.False(BluetoothRadioOffPolicy.SuppressesDisconnectAlerts(radioIsOn: true));
        Assert.False(BluetoothRadioOffPolicy.InterceptsConnect(radioIsOn: true));
    }
}
