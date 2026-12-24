using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceUseSectionTests
{
    [Fact]
    public void Disconnected_use_section_asks_to_connect_with_a_left_aligned_connect_action()
    {
        var section = DeviceUseSection.For(isConnected: false);

        Assert.Equal("Esse acessório não está conectado ou não está em uso. Conectá-lo agora?", section.Description);
        Assert.Equal("Conectar", section.ActionTitle);
        Assert.Equal(DeviceUseAction.Connect, section.Action);
        Assert.True(section.AlignActionLeft);
    }

    [Fact]
    public void Connected_use_section_explains_disconnect_and_offers_the_disconnect_button()
    {
        var section = DeviceUseSection.For(isConnected: true);

        Assert.Equal("Este acessório está conectado. Desconectá-lo agora?", section.Description);
        Assert.Equal("Desconectar", section.ActionTitle);
        Assert.Equal(DeviceUseAction.Disconnect, section.Action);
        Assert.True(section.AlignActionLeft);
    }
}
