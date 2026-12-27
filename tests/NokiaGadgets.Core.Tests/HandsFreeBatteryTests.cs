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

    [Theory]
    [InlineData(@"BTHENUM\{0000111e-0000-1000-8000-00805f9b34fb}_HCIBYPASS_LOCALMFG&001d\6&74aa39c&0&60F43AB49A6F_C00000000")]
    [InlineData(@"\\?\BTHENUM#{0000111e-0000-1000-8000-00805f9b34fb}_HCIBYPASS_LOCALMFG&001d#6&74aa39c&0&60F43AB49A6F_C00000000#{b142fc3e-fa4e-460b-8abc-072b628b3c70}")]
    [InlineData(@"BTHENUM\Dev_60F43AB49A6F\6&74aa39c&0&BluetoothDevice_60F43AB49A6F")]
    [InlineData(@"BTHLE\DEV_60F43AB49A6F\7&1234&0&BluetoothLEDevice_60F43AB49A6F")]
    [InlineData(@"BTHENUM\{0000110b-0000-1000-8000-00805f9b34fb}_LOCALMFG&001d\6&74aa39c&0&60F43AB49A6F_C00000000")]
    [InlineData(@"Bluetooth#Bluetooth00:11:22:33:44:55-60:f4:3a:b4:9a:6f")]
    [InlineData(@"BluetoothLE#BluetoothLE00:11:22:33:44:55-60:f4:3a:b4:9a:6f")]
    public void Reads_the_bluetooth_address_of_any_windows_battery_node(string id)
    {
        Assert.Equal("60:F4:3A:B4:9A:6F", HandsFreeBattery.TryBatteryAddressFromDeviceId(id));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(@"USB\VID_1234\60F43AB49A6F")]
    [InlineData(@"SWD\MMDEVAPI\{0.0.0.00000000}.{4233ff9e-0000-0000-0000-000000000000}")]
    public void Ignores_battery_nodes_without_a_bluetooth_address(string? id)
    {
        Assert.Null(HandsFreeBattery.TryBatteryAddressFromDeviceId(id));
    }

    [Fact]
    public void Reads_a_single_byte_array_battery_value()
    {
        Assert.Equal(70, HandsFreeBattery.TryReadPercent(new byte[] { 70 }));
        Assert.Null(HandsFreeBattery.TryReadPercent(new byte[] { 70, 80 }));
    }

    [Fact]
    public void Ignores_device_ids_that_are_not_hands_free()
    {
        Assert.Null(HandsFreeBattery.TryAddressFromDeviceId(
            @"BTHENUM\DEV_60F43AB49A6F\7&B9DDAAE&0&BLUETOOTHDEVICE_60F43AB49A6F"));
    }
}
