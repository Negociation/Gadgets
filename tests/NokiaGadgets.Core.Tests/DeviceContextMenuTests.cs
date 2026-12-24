using System.Linq;
using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceContextMenuTests
{
    [Fact]
    public void Disconnected_gadget_context_menu_offers_connect()
    {
        var menu = DeviceContextMenu.For(isConnected: false);

        Assert.Equal("Conectar", menu.ConnectionActionTitle);
        Assert.Equal(DeviceUseAction.Connect, menu.ConnectionAction);
    }

    [Fact]
    public void Connected_gadget_context_menu_offers_disconnect()
    {
        var menu = DeviceContextMenu.For(isConnected: true);

        Assert.Equal("Desconectar", menu.ConnectionActionTitle);
        Assert.Equal(DeviceUseAction.Disconnect, menu.ConnectionAction);
    }

    [Fact]
    public void Context_menu_exposes_wizard_for_simulating_old_device_setup()
    {
        Assert.Equal("Wizard", DeviceContextMenu.WizardTitle);
    }

    [Fact]
    public void Bluetooth_tile_menu_includes_details_with_an_icon_for_every_action()
    {
        var actions = DeviceContextMenu.ActionsFor(
            isConnected: true,
            showsConnection: true,
            showsWizard: true,
            isPinned: false);

        Assert.Equal(
            new[]
            {
                DeviceContextMenu.DisconnectId,
                DeviceContextMenu.PinId,
                DeviceContextMenu.WizardId,
                DeviceContextMenu.DetailsId,
                DeviceContextMenu.RemoveId
            },
            actions.Select(action => action.Id));
        Assert.All(actions, action => Assert.False(string.IsNullOrWhiteSpace(action.Glyph)));
        Assert.Equal("\uE946", actions.Single(action => action.Id == DeviceContextMenu.DetailsId).Glyph);
    }

    [Fact]
    public void Wired_and_nfc_tile_menus_keep_details_without_bluetooth_connect()
    {
        var wired = DeviceContextMenu.ActionsFor(
            isConnected: true,
            showsConnection: false,
            showsWizard: false,
            isPinned: true);

        Assert.DoesNotContain(wired, action => action.Id == DeviceContextMenu.ConnectId);
        Assert.DoesNotContain(wired, action => action.Id == DeviceContextMenu.DisconnectId);
        Assert.Contains(wired, action => action.Id == DeviceContextMenu.DetailsId);
        Assert.Equal(DeviceContextMenu.UnpinId, wired[0].Id);
    }
}
