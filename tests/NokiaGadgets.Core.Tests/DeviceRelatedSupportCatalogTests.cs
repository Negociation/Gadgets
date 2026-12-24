using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceRelatedSupportCatalogTests
{
    [Fact]
    public void Related_support_exposes_the_four_device_help_links()
    {
        Assert.Equal("suporte-relacionado", DeviceRelatedSupportCatalog.CategoryId);
        Assert.Equal("RelatedSupport_CategoryTitle", DeviceRelatedSupportCatalog.CategoryTitleKey);
        Assert.Equal("RelatedSupport_HelpWithDevices", DeviceRelatedSupportCatalog.SectionTitleKey);
        Assert.Equal(
            new[]
            {
                "RelatedSupport_Link_PairHeadphones",
                "RelatedSupport_Link_Miracast",
                "RelatedSupport_Link_ToggleBluetooth",
                "RelatedSupport_Link_ReinstallDrivers"
            },
            DeviceRelatedSupportCatalog.Links.Select(link => link.TitleKey));
    }
}
