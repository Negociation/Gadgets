using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class BluetoothRadioCommandTests
{
    [Fact]
    public void Disconnect_command_roundtrip_keeps_address_and_request_id()
    {
        var encoded = BluetoothRadioCommandCodec.Encode(
            new BluetoothRadioCommand("req-1", BluetoothRadioAction.Disconnect, "60:F4:3A:B4:9A:6F"));

        var decoded = BluetoothRadioCommandCodec.TryDecode(encoded);

        Assert.NotNull(decoded);
        Assert.Equal("req-1", decoded!.RequestId);
        Assert.Equal(BluetoothRadioAction.Disconnect, decoded.Action);
        Assert.Equal("60:F4:3A:B4:9A:6F", decoded.BluetoothAddress);
    }

    [Fact]
    public void Classic_audio_disconnect_targets_handsfree_headset_and_a2dp()
    {
        Assert.Contains(ClassicBluetoothAudioServices.Handsfree, ClassicBluetoothAudioServices.ProfileIds);
        Assert.Contains(ClassicBluetoothAudioServices.Headset, ClassicBluetoothAudioServices.ProfileIds);
        Assert.Contains(ClassicBluetoothAudioServices.AudioSink, ClassicBluetoothAudioServices.ProfileIds);
    }

    [Fact]
    public void Disconnect_plan_covers_ble_and_classic_when_both_radios_are_connected()
    {
        var plan = BluetoothDisconnectPlan.For(bleConnected: true, classicConnected: true);

        Assert.True(plan.DisconnectBle);
        Assert.True(plan.DisconnectClassic);
    }

    [Fact]
    public void Disconnect_plan_still_drops_classic_when_the_address_is_not_ble()
    {
        var plan = BluetoothDisconnectPlan.For(bleConnected: false, classicConnected: true);

        Assert.False(plan.DisconnectBle);
        Assert.True(plan.DisconnectClassic);
    }

    [Fact]
    public void Ble_only_accessory_does_not_ask_the_classic_radio_to_disconnect()
    {
        var plan = BluetoothDisconnectPlan.For(bleConnected: true, classicConnected: false);

        Assert.True(plan.DisconnectBle);
        Assert.False(plan.DisconnectClassic);
    }
}
