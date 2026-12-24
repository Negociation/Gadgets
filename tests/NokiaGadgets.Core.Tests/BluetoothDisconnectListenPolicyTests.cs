using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class BluetoothDisconnectListenPolicyTests
{
    [Fact]
    public void Gatt_listening_pauses_while_disconnect_is_pending_and_the_link_is_still_up()
    {
        Assert.False(BluetoothDisconnectListenPolicy.ShouldListen(disconnectPending: true, isConnected: true));
    }

    [Fact]
    public void Gatt_listening_resumes_after_the_accessory_connects_again()
    {
        Assert.True(BluetoothDisconnectListenPolicy.ShouldListen(disconnectPending: false, isConnected: true));
    }

    [Fact]
    public void Disconnect_request_ends_once_the_accessory_is_disconnected()
    {
        Assert.True(BluetoothDisconnectListenPolicy.ShouldClearRequest(isConnected: false));
        Assert.False(BluetoothDisconnectListenPolicy.ShouldClearRequest(isConnected: true));
    }

    [Fact]
    public void Disconnect_is_confirmed_only_when_neither_radio_stays_connected()
    {
        Assert.True(BluetoothDisconnectListenPolicy.IsDisconnected(bleConnected: false, classicConnected: false));
        Assert.False(BluetoothDisconnectListenPolicy.IsDisconnected(bleConnected: true, classicConnected: false));
        Assert.False(BluetoothDisconnectListenPolicy.IsDisconnected(bleConnected: false, classicConnected: true));
    }

    [Fact]
    public void Hold_file_round_trips_the_addresses_waiting_to_drop()
    {
        var encoded = BluetoothDisconnectHoldCodec.Encode(new[] { "90:59:AF:15:11:BF", "5C:31:3E:3B:95:9D" });

        var decoded = BluetoothDisconnectHoldCodec.Decode(encoded);

        Assert.Equal(new[] { "90:59:AF:15:11:BF", "5C:31:3E:3B:95:9D" }, decoded);
        Assert.True(BluetoothDisconnectHoldCodec.Contains(encoded, "9059af1511bf"));
    }
}
