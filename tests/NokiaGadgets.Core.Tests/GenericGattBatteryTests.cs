using System.Text;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class GenericGattBatteryTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(78)]
    [InlineData(100)]
    public void Standard_byte_preserves_valid_battery_levels(int level)
    {
        Assert.Equal(level, GenericGattBattery.Parse(new[] { (byte)level }));
    }

    [Theory]
    [InlineData(101)]
    [InlineData(255)]
    public void Out_of_range_byte_is_unavailable(int level)
    {
        Assert.Null(GenericGattBattery.Parse(new[] { (byte)level }));
    }

    [Theory]
    [InlineData("")]
    [InlineData("N/A")]
    [InlineData("n/a")]
    [InlineData(" N/A\0")]
    [InlineData("101")]
    [InlineData("-1")]
    [InlineData("unknown")]
    public void Missing_or_invalid_text_is_unavailable(string text)
    {
        Assert.Null(GenericGattBattery.Parse(Encoding.UTF8.GetBytes(text)));
    }

    [Theory]
    [InlineData("00", 0)]
    [InlineData("0%", 0)]
    [InlineData("75%", 75)]
    [InlineData("100", 100)]
    public void Numeric_text_is_read_as_a_percentage(string text, int expected)
    {
        Assert.Equal(expected, GenericGattBattery.Parse(Encoding.UTF8.GetBytes(text)));
    }

    [Theory]
    [InlineData("Edifier W820BT", true, null, true, "N/A")]
    [InlineData("Unknown headset", true, null, true, "N/A")]
    [InlineData("Unknown headset", true, 101, true, "N/A")]
    [InlineData("Edifier W820BT", true, 0, true, "0%")]
    [InlineData("Edifier W820BT", true, 100, true, "100%")]
    [InlineData("Edifier W820BT", false, null, false, "")]
    [InlineData("Nokia BH-121", true, null, false, "")]
    [InlineData("Treasure Tag", true, null, false, "")]
    [InlineData("Nokia BH-121", true, 55, true, "55%")]
    public void Device_badge_shows_unavailable_only_for_connected_generic_devices(
        string name, bool connected, int? percent, bool visible, string text)
    {
        var device = ConnectedDevice.Create("60:F4:3A:B4:9A:6F", name, connected, percent);

        var badge = BatteryBadge.ForDevice(device);

        Assert.Equal(visible, badge.IsVisible);
        Assert.Equal(text, badge.Text);
    }

    [Theory]
    [InlineData("AUDIO:35524175C48927FF")]
    [InlineData("NFC:000000000910")]
    public void Non_bluetooth_device_without_battery_keeps_badge_hidden(string address)
    {
        var badge = BatteryBadge.ForDevice(ConnectedDevice.Create(address, "Device", true));

        Assert.False(badge.IsVisible);
    }

    [Fact]
    public void Missing_response_is_unavailable()
    {
        Assert.Null(GenericGattBattery.Parse(null));
    }
}
