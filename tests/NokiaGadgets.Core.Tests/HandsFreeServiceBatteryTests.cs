using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class HandsFreeServiceBatteryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-handsfree-battery-" + Guid.NewGuid().ToString("N"));

    public HandsFreeServiceBatteryTests()
    {
        Directory.CreateDirectory(_folder);
    }

    [Theory]
    [InlineData("0", 0)]
    [InlineData("70", 70)]
    [InlineData("100", 100)]
    public void Applies_battery_reported_by_connected_generic_headset(string value, int expected)
    {
        Write("batterylevel|" + value + "\n");

        var result = DeviceHubServiceBattery.ApplyHandsFree(new[] { Parse() }, _folder);

        Assert.Equal(expected, result[0].BatteryPercent);
    }

    [Fact]
    public void Preserves_existing_battery_and_mapped_nokia_devices()
    {
        Write("batterylevel|70\n");
        var existing = Parse(extra: "batterylevel|40\n");
        var nokia = Parse(name: "Nokia BH-121");

        var result = DeviceHubServiceBattery.ApplyHandsFree(new[] { existing, nokia }, _folder);

        Assert.Equal(40, result[0].BatteryPercent);
        Assert.Null(result[1].BatteryPercent);
        Assert.Null(DeviceHubServiceBattery.ReadHandsFree(
            ConnectedDevice.Create("60:F4:3A:B4:9A:6F", "Nokia BH-121", true), _folder));
    }

    [Theory]
    [InlineData("state|negotiating\n")]
    [InlineData("batterylevel|101\n")]
    [InlineData("batterylevel|N/A\n")]
    public void Ignores_missing_or_invalid_battery(string content)
    {
        Write(content);

        var result = DeviceHubServiceBattery.ApplyHandsFree(new[] { Parse() }, _folder);

        Assert.Null(result[0].BatteryPercent);
    }

    [Fact]
    public void Ignores_disconnected_device_and_separate_service_files()
    {
        File.WriteAllText(
            Path.Combine(_folder, "service-battery-60F43AB49A6F.txt"),
            "btaddress|60F43AB49A6F\nbatterylevel|80\nend|1\n");
        Assert.Null(DeviceHubServiceBattery.ApplyHandsFree(new[] { Parse() }, _folder)[0].BatteryPercent);

        Write("batterylevel|70\n");
        Assert.Null(DeviceHubServiceBattery.ApplyHandsFree(new[] { Parse(state: "BDS_PAIRED") }, _folder)[0].BatteryPercent);
    }

    [Fact]
    public void Reads_battery_for_connected_device_missing_from_device_hub()
    {
        Write("batterylevel|90\n");

        var device = ConnectedDevice.Create("60:F4:3A:B4:9A:6F", "EDIFIER W820BT", true);

        Assert.Equal(90, DeviceHubServiceBattery.ReadHandsFree(device, _folder));
        Assert.Contains("batterylevel|90", DeviceHubServiceBattery.ReadHandsFreeDiagnostics(_folder));
    }

    private void Write(string content)
    {
        File.WriteAllText(
            Path.Combine(_folder, "handsfree-battery-60F43AB49A6F.txt"),
            "btaddress|60F43AB49A6F\n" + content + "end|1\n");
    }

    private static DeviceHubDeviceFile Parse(string state = "BDS_CONNECTED", string name = "EDIFIER W820BT", string extra = "")
    {
        return DeviceHubDeviceFile.TryParse(
            "btaddress|60:F4:3A:B4:9A:6F\nname|" + name + "\nstate|" + state + "\n" + extra)!;
    }

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }
}
