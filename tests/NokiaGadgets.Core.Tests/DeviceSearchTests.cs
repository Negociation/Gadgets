using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceSearchTests
{
    [Fact]
    public void Empty_search_keeps_every_gadget_and_the_add_tile()
    {
        var items = DeviceGridFactory.Create(SampleDevices());

        var filtered = DeviceSearch.Filter(items, "  ");

        Assert.Equal(items.Count, filtered.Count);
        Assert.True(filtered[^1].IsAddDevice);
    }

    [Fact]
    public void Search_filters_gadgets_by_name_and_keeps_the_add_tile()
    {
        var items = DeviceGridFactory.Create(SampleDevices());

        var filtered = DeviceSearch.Filter(items, "bh-121");

        Assert.Equal(2, filtered.Count);
        Assert.Equal("Nokia BH-121", filtered[0].DisplayName);
        Assert.True(filtered[1].IsAddDevice);
    }

    private static ConnectedDevice[] SampleDevices()
    {
        return new[]
        {
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true)
        };
    }
}
