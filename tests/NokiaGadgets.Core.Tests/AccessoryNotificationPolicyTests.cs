using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryNotificationPolicyTests
{
    [Fact]
    public void Connect_toast_shows_only_when_the_accessory_becomes_connected_and_the_choice_asks_for_it()
    {
        Assert.True(AccessoryNotificationPolicy.ShouldShowConnectToast(
            wasConnected: false,
            isConnected: true,
            DeviceNotificationCatalog.ShowNotificationChoice));
        Assert.False(AccessoryNotificationPolicy.ShouldShowConnectToast(
            wasConnected: true,
            isConnected: true,
            DeviceNotificationCatalog.ShowNotificationChoice));
        Assert.False(AccessoryNotificationPolicy.ShouldShowConnectToast(
            wasConnected: false,
            isConnected: true,
            DeviceNotificationCatalog.NoActionChoice));
    }

    [Fact]
    public void Disconnect_toast_shows_only_when_the_accessory_becomes_disconnected_and_the_choice_asks_for_it()
    {
        Assert.True(AccessoryNotificationPolicy.ShouldShowDisconnectToast(
            wasConnected: true,
            isConnected: false,
            DeviceNotificationCatalog.ShowNotificationChoice));
        Assert.False(AccessoryNotificationPolicy.ShouldShowDisconnectToast(
            wasConnected: false,
            isConnected: false,
            DeviceNotificationCatalog.ShowNotificationChoice));
        Assert.False(AccessoryNotificationPolicy.ShouldShowDisconnectToast(
            wasConnected: true,
            isConnected: false,
            DeviceNotificationCatalog.NoActionChoice));
    }

    [Fact]
    public void Low_battery_toast_shows_when_the_accessory_crosses_into_the_low_range()
    {
        Assert.True(AccessoryNotificationPolicy.ShouldShowLowBatteryToast(
            previousPercent: 21,
            currentPercent: 20,
            isConnected: true,
            DeviceNotificationCatalog.ShowNotificationChoice));
        Assert.False(AccessoryNotificationPolicy.ShouldShowLowBatteryToast(
            previousPercent: 21,
            currentPercent: 20,
            isConnected: true,
            DeviceNotificationCatalog.NoActionChoice));
        Assert.False(AccessoryNotificationPolicy.ShouldShowLowBatteryToast(
            previousPercent: 21,
            currentPercent: 20,
            isConnected: false,
            DeviceNotificationCatalog.ShowNotificationChoice));
    }

    [Theory]
    [InlineData(21, 20)]
    [InlineData(16, 15)]
    [InlineData(11, 10)]
    [InlineData(6, 5)]
    [InlineData(40, 8)]
    [InlineData(18, 14)]
    public void Low_battery_toast_repeats_at_every_five_percent_step(int previous, int current)
    {
        Assert.True(AccessoryNotificationPolicy.ShouldShowLowBatteryToast(
            previous,
            current,
            isConnected: true,
            DeviceNotificationCatalog.ShowNotificationChoice));
    }

    [Theory]
    [InlineData(20, 19)]
    [InlineData(19, 16)]
    [InlineData(15, 15)]
    [InlineData(5, 1)]
    [InlineData(10, 15)]
    [InlineData(30, 25)]
    public void Low_battery_toast_stays_quiet_between_steps_and_while_the_level_rises(int previous, int current)
    {
        Assert.False(AccessoryNotificationPolicy.ShouldShowLowBatteryToast(
            previous,
            current,
            isConnected: true,
            DeviceNotificationCatalog.ShowNotificationChoice));
    }

    [Theory]
    [InlineData(20, true)]
    [InlineData(12, true)]
    [InlineData(21, false)]
    [InlineData(80, false)]
    public void Low_battery_toast_shows_on_the_first_reading_of_a_connection_that_is_already_low(int current, bool expected)
    {
        Assert.Equal(expected, AccessoryNotificationPolicy.ShouldShowLowBatteryToast(
            previousPercent: null,
            current,
            isConnected: true,
            DeviceNotificationCatalog.ShowNotificationChoice));
    }

    [Fact]
    public void Legacy_portuguese_show_choice_still_triggers_the_connect_toast()
    {
        Assert.True(AccessoryNotificationPolicy.ShouldShowConnectToast(
            wasConnected: false,
            isConnected: true,
            "Mostrar Notificação"));
    }
}
