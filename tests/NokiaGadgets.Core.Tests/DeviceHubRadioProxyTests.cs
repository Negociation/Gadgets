using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceHubRadioProxyTests
{
    [Fact]
    public void Mobile_uses_the_oem_bluetooth_radio_controller()
    {
        Assert.True(DeviceHubRadioProxy.UsesOemRadioController(isDesktop: false));
        Assert.False(DeviceHubRadioProxy.UsesOemRadioController(isDesktop: true));
    }

    [Fact]
    public void Oem_radio_controller_matches_the_device_hub_com_contract()
    {
        Assert.Equal("101C5B9F-C6F7-41C4-815B-69AAC1ECA0A9", DeviceHubRadioProxy.ControllerClsid);
        Assert.Equal("BB431756-4878-46C3-A8FC-EC95FF2DF54D", DeviceHubRadioProxy.RadioControllerIid);
        Assert.Equal(8, DeviceHubRadioProxy.ConnectDeviceSlot);
        Assert.Equal(9, DeviceHubRadioProxy.DisconnectDeviceSlot);
    }

    [Fact]
    public void Mobile_connect_and_disconnect_call_the_oem_radio_instead_of_the_desktop_monitor()
    {
        var controller = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Services", "WinRtBluetoothConnectionController.cs"));
        var radio = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Services", "WinRtBtRadioController.cs"));

        var mobile = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Services", "AccessoryConnectionRadios.cs"));
        var composition = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Services", "MonitoringCompositionRoot.cs"));
        Assert.Contains("IAccessoryConnectionRadio", controller);
        Assert.Contains("WinRtBtRadioController.Connect", mobile);
        Assert.Contains("WinRtBtRadioController.Disconnect", mobile);
        Assert.Contains("MobileAccessoryConnectionRadio", composition);
        Assert.DoesNotContain("DevicePlatform.IsDesktop", controller);
        Assert.Contains(DeviceHubRadioProxy.ControllerClsid, radio);
        Assert.Contains(DeviceHubRadioProxy.RadioControllerIid, radio);
        Assert.Contains("ConnectDevice", radio);
        Assert.Contains("DisconnectDevice", radio);
        Assert.DoesNotContain("WinRtBluetoothRadioBridge", radio);
    }

    [Fact]
    public void Mobile_package_declares_interop_services_like_the_legacy_gadgets_app()
    {
        var manifest = File.ReadAllText(RepoFile("src", "NokiaGadgets.Uwp", "Package.appxmanifest"));
        Assert.Contains(@"rescap:Capability Name=""interopServices""", manifest);
        Assert.Contains(@"Version=""1.0.18.0""", manifest);
    }

    private static string RepoFile(params string[] parts)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(new[] { directory.FullName }.Concat(parts).ToArray());
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(string.Join("/", parts));
    }
}
