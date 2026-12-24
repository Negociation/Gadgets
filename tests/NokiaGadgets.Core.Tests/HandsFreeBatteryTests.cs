using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class HandsFreeBatteryTests
{
    [Fact]
    public void Reads_the_windows_hands_free_battery_byte()
    {
        Assert.Equal(80, HandsFreeBattery.TryReadPercent((byte)80));
        Assert.Equal(80, HandsFreeBattery.TryReadPercent(80));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(101)]
    public void Rejects_values_outside_the_battery_percent_range(int value)
    {
        Assert.Null(HandsFreeBattery.TryReadPercent(value));
    }

    [Fact]
    public void Reads_the_bluetooth_address_from_the_hands_free_ag_device_id()
    {
        var address = HandsFreeBattery.TryAddressFromDeviceId(
            @"BTHENUM\{0000111E-0000-1000-8000-00805F9B34FB}_LOCALMFG&0002\7&B9DDAAE&0&60F43AB49A6F_C00000000");

        Assert.Equal("60:F4:3A:B4:9A:6F", address);
    }

    [Fact]
    public void Ignores_device_ids_that_are_not_hands_free()
    {
        Assert.Null(HandsFreeBattery.TryAddressFromDeviceId(
            @"BTHENUM\DEV_60F43AB49A6F\7&B9DDAAE&0&BLUETOOTHDEVICE_60F43AB49A6F"));
    }
}
