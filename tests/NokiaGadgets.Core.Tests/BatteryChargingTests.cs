using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class BatteryChargingTests
{
    [Theory]
    [InlineData(0x33, true)]
    [InlineData(0x23, false)]
    [InlineData(0x03, false)]
    public void Battery_power_state_reports_charging_only_when_charge_bits_are_set(byte powerState, bool expectedCharging)
    {
        Assert.Equal(expectedCharging, BatteryPowerState.IsCharging(powerState));
    }

    [Theory]
    [InlineData(0, "\uE85A")]
    [InlineData(14, "\uE85B")]
    [InlineData(50, "\uE85F")]
    [InlineData(87, "\uE862")]
    [InlineData(95, "\uE83E")]
    [InlineData(100, "\uEA93")]
    public void Charging_badge_uses_fluent_charging_glyph(int batteryPercent, string expectedGlyph)
    {
        var badge = BatteryBadge.For(isConnected: true, batteryPercent, isCharging: true);

        Assert.Equal(expectedGlyph, badge.Glyph);
        Assert.Equal(batteryPercent + "%", badge.Text);
    }

    [Fact]
    public void Connected_device_keeps_charging_flag_only_while_connected()
    {
        var charging = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 12, isCharging: true);
        var disconnected = ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: false, batteryPercent: 12, isCharging: true);

        Assert.True(charging.IsCharging);
        Assert.False(disconnected.IsCharging);
    }
}
