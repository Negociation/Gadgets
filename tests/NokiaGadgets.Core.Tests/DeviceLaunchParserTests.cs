using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceLaunchParserTests
{
    [Fact]
    public void Toast_and_tile_arguments_expose_the_bluetooth_address()
    {
        Assert.Equal("60:F4:3A:B4:9A:6F", DeviceLaunchParser.TryGetAddress("device=60:F4:3A:B4:9A:6F"));
    }

    [Fact]
    public void Missing_or_unrelated_arguments_do_not_open_a_device()
    {
        Assert.Null(DeviceLaunchParser.TryGetAddress(null));
        Assert.Null(DeviceLaunchParser.TryGetAddress(""));
        Assert.Null(DeviceLaunchParser.TryGetAddress("wizard=60:F4:3A:B4:9A:6F"));
    }
}
