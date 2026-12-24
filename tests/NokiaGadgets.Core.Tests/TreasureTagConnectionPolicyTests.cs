using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagConnectionPolicyTests
{
    [Theory]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.Valora)]
    public void Tag_keeps_the_ble_link_unless_the_user_disconnected_it(AccessoryKind kind)
    {
        Assert.True(TreasureTagConnectionPolicy.ShouldMaintain(kind, manuallyDisconnected: false, disconnectPending: false));
        Assert.False(TreasureTagConnectionPolicy.ShouldMaintain(kind, manuallyDisconnected: true, disconnectPending: false));
        Assert.False(TreasureTagConnectionPolicy.ShouldMaintain(kind, manuallyDisconnected: false, disconnectPending: true));
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTagMini)]
    [InlineData(AccessoryKind.WirelessCharger)]
    public void Accessories_without_tag_button_listening_do_not_use_the_tag_reconnect(AccessoryKind kind)
    {
        Assert.False(TreasureTagConnectionPolicy.ShouldMaintain(
            kind,
            manuallyDisconnected: false,
            disconnectPending: false));
    }
}
