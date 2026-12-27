using System.Xml.Linq;
using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class BluetoothDisconnectPlatformTests
{
    [Fact]
    public void Mobile_disconnects_a_device_that_only_device_hub_reports_as_connected()
    {
        var plan = BluetoothDisconnectPlan.For(bleConnected: false, classicConnected: false, deviceHubConnected: true);

        Assert.False(plan.DisconnectBle);
        Assert.True(plan.DisconnectClassic);
    }

    [Theory]
    [InlineData(false, false, false, false)]
    [InlineData(true, false, false, true)]
    [InlineData(false, true, true, false)]
    [InlineData(true, true, true, true)]
    public void Device_hub_state_preserves_the_transports_reported_by_windows(
        bool ble, bool classic, bool deviceHub, bool expectedBle)
    {
        var plan = BluetoothDisconnectPlan.For(ble, classic, deviceHub);

        Assert.Equal(expectedBle, plan.DisconnectBle);
        Assert.Equal(classic || (deviceHub && !ble), plan.DisconnectClassic);
    }

    [Fact]
    public void Removal_disconnect_command_roundtrips()
    {
        var encoded = BluetoothRadioCommandCodec.Encode(
            new BluetoothRadioCommand("req-2", BluetoothRadioAction.DisconnectRemovedDevice, "60:F4:3A:B4:9A:6F"));

        var decoded = BluetoothRadioCommandCodec.TryDecode(encoded);

        Assert.Equal(BluetoothRadioAction.DisconnectRemovedDevice, decoded!.Action);
    }

    [Fact]
    public void Desktop_builds_declare_the_full_trust_monitor_while_mobile_manifest_omits_it()
    {
        var root = FindRoot();
        var project = XDocument.Load(Path.Combine(root, "src", "NokiaGadgets.Uwp", "NokiaGadgets.Uwp.csproj"));
        var target = project.Descendants().SingleOrDefault(element =>
            element.Name.LocalName == "Target" && (string?)element.Attribute("Name") == "PrepareDesktopMonitorManifest");

        Assert.NotNull(target);
        Assert.Contains("ARM", (string?)target!.Attribute("Condition"));
        var generator = project.Descendants().Single(element =>
            element.Name.LocalName == "UsingTask" && (string?)element.Attribute("TaskName") == "CreateDesktopMonitorManifest");
        Assert.Contains(target.Descendants(), element => element.Name.LocalName == "CreateDesktopMonitorManifest");
        Assert.Contains("windows.fullTrustProcess", generator.Value);
        Assert.Contains("runFullTrust", generator.Value);

        var mobile = File.ReadAllText(Path.Combine(root, "src", "NokiaGadgets.Uwp", "Package.appxmanifest"));
        Assert.DoesNotContain("windows.fullTrustProcess", mobile);
        Assert.DoesNotContain("runFullTrust", mobile);
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null && !File.Exists(Path.Combine(directory.FullName, "NokiaGadgets.sln")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException();
    }
}
