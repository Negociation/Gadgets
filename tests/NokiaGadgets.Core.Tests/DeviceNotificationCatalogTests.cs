using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceNotificationCatalogTests
{
    [Theory]
    [InlineData(AccessoryKind.Bh121)]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.WirelessCharger)]
    [InlineData(AccessoryKind.Dt910)]
    public void Every_device_always_gets_the_connect_notification_option(AccessoryKind kind)
    {
        var options = DeviceNotificationCatalog.For(kind);

        Assert.Equal(DeviceNotificationCatalog.ConnectOptionId, options[0].Id);
        Assert.Equal("Quando eu conectar ou desconectar este acessório", options[0].Title);
        Assert.Equal(DeviceNotificationControlKind.Choice, options[0].ControlKind);
        Assert.Equal(new[] { DeviceChoiceIds.None, DeviceChoiceIds.Show }, options[0].Choices);
        Assert.True(options[0].IsParentOption);
    }

    [Theory]
    [InlineData(AccessoryKind.Bh121)]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.Valora)]
    [InlineData(AccessoryKind.W820Bt)]
    [InlineData(AccessoryKind.SurfaceSlimPen2)]
    public void Battery_devices_add_the_low_battery_notification_as_an_extra(AccessoryKind kind)
    {
        var options = DeviceNotificationCatalog.For(kind);

        Assert.Contains(options, option =>
            option.Id == DeviceNotificationCatalog.BatteryLowOptionId
            && option.Title == "Quando a bateria deste acessório estiver fraca"
            && option.ControlKind == DeviceNotificationControlKind.Choice
            && !option.IsParentOption);
    }

    [Theory]
    [InlineData(AccessoryKind.WirelessCharger)]
    [InlineData(AccessoryKind.Dt910)]
    [InlineData(AccessoryKind.Cr200)]
    public void Devices_without_accessory_battery_skip_the_low_battery_notification(AccessoryKind kind)
    {
        var options = DeviceNotificationCatalog.For(kind);

        Assert.DoesNotContain(options, option => option.Id == DeviceNotificationCatalog.BatteryLowOptionId);
    }

    [Fact]
    public void Dt903_adds_the_led_notification_toggle_as_an_extra()
    {
        var options = DeviceNotificationCatalog.For(AccessoryKind.WirelessCharger);
        var led = Assert.Single(options, option => option.Id == DeviceNotificationCatalog.LedOptionId);

        Assert.Equal("Ativar Notificação LED no dispositivo", led.Title);
        Assert.Equal(DeviceNotificationControlKind.Toggle, led.ControlKind);
        Assert.False(led.IsParentOption);
        Assert.Null(led.ServiceUuid);
        Assert.Null(led.CharacteristicUuid);
    }

    [Fact]
    public void Dt903_adds_the_notification_exclusion_row_after_the_led_toggle()
    {
        var options = DeviceNotificationCatalog.For(AccessoryKind.WirelessCharger);
        var exclusions = Assert.Single(options, option => option.Id == DeviceNotificationCatalog.ExclusionOptionId);

        Assert.Equal("Exclusões", exclusions.Title);
        Assert.Equal(DeviceNotificationControlKind.Navigate, exclusions.ControlKind);
        Assert.Equal(
            new[]
            {
                DeviceNotificationCatalog.ConnectOptionId,
                DeviceNotificationCatalog.LedOptionId,
                DeviceNotificationCatalog.ExclusionOptionId,
                DeviceNotificationCatalog.FocusOptionId
            },
            options.Select(option => option.Id));
    }

    [Fact]
    public void Dt903_adds_the_focus_quiet_hours_toggle()
    {
        var options = DeviceNotificationCatalog.For(AccessoryKind.WirelessCharger);
        var focus = Assert.Single(options, option => option.Id == DeviceNotificationCatalog.FocusOptionId);

        Assert.Equal("Considerar o modo Foco", focus.Title);
        Assert.Equal(DeviceNotificationControlKind.Toggle, focus.ControlKind);
        Assert.Equal("1", DeviceNotificationCatalog.DefaultToggleValue(DeviceNotificationCatalog.FocusOptionId));
    }

    [Fact]
    public void Headset_notifications_stay_on_connect_and_battery_without_led()
    {
        var options = DeviceNotificationCatalog.For(AccessoryKind.Bh121);

        Assert.Equal(
            new[] { DeviceNotificationCatalog.ConnectOptionId, DeviceNotificationCatalog.BatteryLowOptionId },
            options.Select(option => option.Id));
    }

    [Fact]
    public void Treasure_tag_notifications_keep_connect_and_battery_before_mute()
    {
        var options = DeviceNotificationCatalog.For(AccessoryKind.TreasureTag);

        Assert.Equal(
            new[]
            {
                DeviceNotificationCatalog.ConnectOptionId,
                DeviceNotificationCatalog.BatteryLowOptionId,
                DeviceNotificationCatalog.MuteOptionId,
                DeviceNotificationCatalog.TagAlertOptionId,
                DeviceNotificationCatalog.InclusionOptionId,
                DeviceNotificationCatalog.FocusOptionId
            },
            options.Select(option => option.Id));
    }

    [Fact]
    public void Treasure_tag_notification_apps_start_as_an_opt_in_list()
    {
        var options = DeviceNotificationCatalog.For(AccessoryKind.TreasureTag);
        var alert = Assert.Single(options, option => option.Id == DeviceNotificationCatalog.TagAlertOptionId);
        var apps = Assert.Single(options, option => option.Id == DeviceNotificationCatalog.InclusionOptionId);

        Assert.Equal(DeviceNotificationControlKind.Toggle, alert.ControlKind);
        Assert.Equal("0", DeviceNotificationCatalog.DefaultToggleValue(DeviceNotificationCatalog.TagAlertOptionId));
        Assert.Equal(DeviceNotificationControlKind.Navigate, apps.ControlKind);
        Assert.Equal("Aplicativos", apps.Title);
    }
}
