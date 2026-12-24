using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DevicePinLabelTests
{
    [Fact]
    public void Unpinned_toggle_shows_desafixado_before_the_switch()
    {
        Assert.Equal("Desafixado", DevicePinLabel.For(isPinned: false));
    }

    [Fact]
    public void Pinned_toggle_shows_fixado_before_the_switch()
    {
        Assert.Equal("Fixado", DevicePinLabel.For(isPinned: true));
    }
}
