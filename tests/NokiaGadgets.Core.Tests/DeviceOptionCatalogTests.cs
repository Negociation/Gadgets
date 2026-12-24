using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceOptionCatalogTests
{
    [Theory]
    [InlineData(AccessoryKind.Bh121)]
    [InlineData(AccessoryKind.WirelessCharger)]
    public void Device_page_lists_use_find_and_customize_as_settings_options(AccessoryKind kind)
    {
        var options = DeviceOptionCatalog.For(kind);

        Assert.Equal(new[] { "Usar", "Fixar no Início", "Encontrar", "Personalizar" }, options.Select(option => option.Title));
        Assert.All(options, option => Assert.False(string.IsNullOrWhiteSpace(option.Description)));
        Assert.Equal(DeviceOptionActionKind.InlineConnect, options[0].ActionKind);
        Assert.Equal(DeviceOptionActionKind.InlinePin, options[1].ActionKind);
        Assert.Equal(DeviceOptionActionKind.OpenSection, options[2].ActionKind);
        Assert.Equal(DeviceOptionActionKind.OpenSection, options[3].ActionKind);
    }

    [Fact]
    public void Treasure_tag_page_inserts_play_sound_between_use_and_pin()
    {
        var options = DeviceOptionCatalog.For(AccessoryKind.TreasureTag);

        Assert.Equal(new[] { "Usar", "Reproduzir som", "Fixar no Início", "Encontrar", "Personalizar" }, options.Select(option => option.Title));
        Assert.Equal(DeviceOptionActionKind.InlineConnect, options[0].ActionKind);
        Assert.Equal(DeviceOptionActionKind.InlinePlayAlert, options[1].ActionKind);
        Assert.Equal(DeviceOptionActionKind.InlinePin, options[2].ActionKind);
        Assert.Equal(DeviceOptionActionKind.OpenSection, options[3].ActionKind);
        Assert.Equal(DeviceOptionActionKind.OpenSection, options[4].ActionKind);
    }

    [Fact]
    public void Use_and_pin_options_stay_on_the_device_page_with_inline_actions()
    {
        var disconnected = DeviceOptionCatalog.For(AccessoryKind.Bh121, isConnected: false);
        var connected = DeviceOptionCatalog.For(AccessoryKind.Bh121, isConnected: true);

        Assert.Equal("Esse acessório não está conectado ou não está em uso. Conectá-lo agora?", disconnected[0].Description);
        Assert.Equal("Conectar", disconnected[0].ActionTitle);
        Assert.Equal("Este acessório está conectado. Desconectá-lo agora?", connected[0].Description);
        Assert.Equal("Desconectar", connected[0].ActionTitle);
        Assert.False(disconnected[0].ShowsChevron);
        Assert.False(disconnected[1].ShowsChevron);
        Assert.True(disconnected[2].ShowsChevron);
    }

    [Fact]
    public void Each_bluetooth_address_gets_its_own_device_page_view_model()
    {
        var first = DevicePageFactory.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true, batteryPercent: 64);
        var second = DevicePageFactory.Create("AA:AA:AA:AA:AA:02", "Treasure Tag", isConnected: false, batteryPercent: 64);

        Assert.NotSame(first, second);
        Assert.Equal("AA:AA:AA:AA:AA:01", first.BluetoothAddress);
        Assert.Equal("AA:AA:AA:AA:AA:02", second.BluetoothAddress);
        Assert.True(first.ShowsConnectionStatus);
        Assert.True(first.ShowsBattery);
        Assert.False(second.ShowsConnectionStatus);
        Assert.False(second.ShowsBattery);
        Assert.Equal(5, first.Options.Count);
    }
}
