using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagGattListenPolicyTests
{
    [Theory]
    [InlineData(AccessoryKind.TreasureTag, true)]
    [InlineData(AccessoryKind.Valora, true)]
    [InlineData(AccessoryKind.TreasureTagMini, false)]
    [InlineData(AccessoryKind.Bh121, false)]
    public void Monitor_listens_for_button_alerts_only_on_tags_that_ring_the_phone(AccessoryKind kind, bool expected)
    {
        Assert.Equal(expected, TreasureTagGattListenPolicy.ShouldListen(kind));
    }

    [Fact]
    public void Treasure_tag_subscription_is_kept_only_after_the_key_press_characteristic_is_listening()
    {
        Assert.False(TreasureTagGattListenPolicy.ShouldRetain(AccessoryKind.TreasureTag, keyPressListening: false, motionListening: false));
        Assert.True(TreasureTagGattListenPolicy.ShouldRetain(AccessoryKind.TreasureTag, keyPressListening: true, motionListening: false));
    }

    [Fact]
    public void Valora_subscription_needs_both_key_press_and_motion()
    {
        Assert.False(TreasureTagGattListenPolicy.ShouldRetain(AccessoryKind.Valora, keyPressListening: true, motionListening: false));
        Assert.False(TreasureTagGattListenPolicy.ShouldRetain(AccessoryKind.Valora, keyPressListening: false, motionListening: true));
        Assert.True(TreasureTagGattListenPolicy.ShouldRetain(AccessoryKind.Valora, keyPressListening: true, motionListening: true));
    }
}
