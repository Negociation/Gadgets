using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceHubServiceBatteryTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-service-battery-" + Guid.NewGuid().ToString("N"));

    public DeviceHubServiceBatteryTests()
    {
        Directory.CreateDirectory(_folder);
    }

    [Fact]
    public void Service_battery_fills_connected_generic_device()
    {
        WriteBattery("80");
        var device = Parse("BDS_CONNECTED");

        var result = DeviceHubServiceBattery.Apply(new[] { device }, _folder);

        Assert.Equal(80, result[0].BatteryPercent);
        Assert.Equal("EDIFIER W820BT", result[0].Name);
        Assert.True(result[0].IsConnected);
    }

    [Fact]
    public void Nokia_battery_has_priority_over_service_battery()
    {
        WriteBattery("80");
        var device = Parse("BDS_CONNECTED", "batterylevel|65\n");

        var result = DeviceHubServiceBattery.Apply(new[] { device }, _folder);

        Assert.Equal(65, result[0].BatteryPercent);
    }

    [Theory]
    [InlineData("BDS_PAIRED", "80")]
    [InlineData("BDS_CONNECTED", "101")]
    [InlineData("BDS_CONNECTED", "-1")]
    [InlineData("BDS_CONNECTED", "")]
    public void Ignores_disconnected_or_invalid_service_battery(string state, string value)
    {
        WriteBattery(value);

        var result = DeviceHubServiceBattery.Apply(new[] { Parse(state) }, _folder);

        Assert.Null(result[0].BatteryPercent);
    }

    [Fact]
    public void Uses_second_location_when_first_has_no_battery()
    {
        var second = Path.Combine(_folder, "second");
        Directory.CreateDirectory(second);
        WriteBattery("");
        File.WriteAllText(
            Path.Combine(second, "service-battery-60F43AB49A6F.txt"),
            "btaddress|60F43AB49A6F\nbatterylevel|0\nend|1\n");

        var result = DeviceHubServiceBattery.Apply(new[] { Parse("BDS_CONNECTED") }, _folder, second);

        Assert.Equal(0, result[0].BatteryPercent);
    }

    [Fact]
    public void Ignores_incomplete_or_mismatched_service_file()
    {
        var path = Path.Combine(_folder, "service-battery-60F43AB49A6F.txt");
        File.WriteAllText(path, "btaddress|60F43AB49A6F\nbatterylevel|80\n");
        Assert.Null(DeviceHubServiceBattery.Apply(new[] { Parse("BDS_CONNECTED") }, _folder)[0].BatteryPercent);

        File.WriteAllText(path, "btaddress|F065DD8FEEF5\nbatterylevel|80\nend|1\n");
        Assert.Null(DeviceHubServiceBattery.Apply(new[] { Parse("BDS_CONNECTED") }, _folder)[0].BatteryPercent);
    }

    private void WriteBattery(string value)
    {
        File.WriteAllText(
            Path.Combine(_folder, "service-battery-60F43AB49A6F.txt"),
            "btaddress|60F43AB49A6F\nbatterylevel|" + value + "\nend|1\n");
    }

    private static DeviceHubDeviceFile Parse(string state, string extra = "")
    {
        return DeviceHubDeviceFile.TryParse(
            "btaddress|60:F4:3A:B4:9A:6F\nname|EDIFIER W820BT\nstate|" + state + "\n" + extra)!;
    }

    public void Dispose()
    {
        Directory.Delete(_folder, recursive: true);
    }
}
