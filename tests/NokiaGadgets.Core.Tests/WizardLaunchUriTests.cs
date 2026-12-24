using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class WizardLaunchUriTests
{
    [Fact]
    public void Compatible_device_uri_carries_wizard_and_device_id()
    {
        var uri = WizardLaunchUri.For("60:F4:3A:B4:9A:6F");

        Assert.Equal("nokia-accessories:wizard?id=60%3AF4%3A3A%3AB4%3A9A%3A6F", uri);
    }

    [Fact]
    public void Parser_reads_the_device_id_from_the_wizard_uri()
    {
        var deviceId = WizardLaunchUri.ParseDeviceId("nokia-accessories:wizard?id=60%3AF4%3A3A%3AB4%3A9A%3A6F");

        Assert.Equal("60:F4:3A:B4:9A:6F", deviceId);
    }

    [Fact]
    public void Misspelled_scheme_is_accepted_and_nfc_uri_is_ignored()
    {
        Assert.Equal(
            "AA:BB:CC:DD:EE:FF",
            WizardLaunchUri.ParseDeviceId("nokia-acessories:wizard?id=AA:BB:CC:DD:EE:FF"));
        Assert.Null(WizardLaunchUri.ParseDeviceId("nokia-accessories:s?p=dt910;sn=000000000910"));
        Assert.Null(WizardLaunchUri.ParseDeviceId("https://example.com"));
        Assert.Null(WizardLaunchUri.ParseDeviceId(null));
    }

    [Fact]
    public void Pending_launch_uses_the_wizard_prefix()
    {
        Assert.Equal("wizard=60:F4:3A:B4:9A:6F", WizardLaunchUri.PendingLaunch("60:F4:3A:B4:9A:6F"));
        Assert.Equal("60:F4:3A:B4:9A:6F", WizardLaunchUri.DeviceIdFromPending("wizard=60:F4:3A:B4:9A:6F"));
        Assert.Null(WizardLaunchUri.DeviceIdFromPending("device=60:F4:3A:B4:9A:6F"));
    }
}
