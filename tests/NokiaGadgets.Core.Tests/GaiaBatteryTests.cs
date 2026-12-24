using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class GaiaBatteryTests
{
    [Fact]
    public void Reads_bh121_battery_percent_from_gaia_ack()
    {
        var raw = new byte[] { 0xFF, 0x01, 0x00, 0x03, 0x00, 0x0A, 0x83, 0x02, 0x00, 0x0E, 0x74 };

        var percent = GaiaBattery.TryReadPercent(raw);

        Assert.Equal(18, percent);
    }
}
