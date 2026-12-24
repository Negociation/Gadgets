using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceViewModelCatalogTests
{
    [Theory]
    [InlineData(AccessoryKind.SurfaceSlimPen2, DeviceViewModelFamily.SurfaceAccessory)]
    [InlineData(AccessoryKind.SurfaceSlimPen, DeviceViewModelFamily.SurfaceAccessory)]
    [InlineData(AccessoryKind.SurfacePen, DeviceViewModelFamily.SurfaceAccessory)]
    [InlineData(AccessoryKind.SurfaceHub2Pen, DeviceViewModelFamily.SurfaceAccessory)]
    [InlineData(AccessoryKind.SurfaceArcMouse, DeviceViewModelFamily.SurfaceAccessory)]
    [InlineData(AccessoryKind.SurfaceKeyboard, DeviceViewModelFamily.SurfaceAccessory)]
    [InlineData(AccessoryKind.TreasureTag, DeviceViewModelFamily.TreasureTag)]
    [InlineData(AccessoryKind.TreasureTagMini, DeviceViewModelFamily.TreasureTag)]
    [InlineData(AccessoryKind.Valora, DeviceViewModelFamily.TreasureTag)]
    [InlineData(AccessoryKind.WirelessCharger, DeviceViewModelFamily.WirelessCharger)]
    [InlineData(AccessoryKind.Bh121, DeviceViewModelFamily.ClassicAudio)]
    [InlineData(AccessoryKind.Md12, DeviceViewModelFamily.ClassicAudio)]
    [InlineData(AccessoryKind.Bh907, DeviceViewModelFamily.ClassicAudio)]
    [InlineData(AccessoryKind.Bh940, DeviceViewModelFamily.ClassicAudio)]
    [InlineData(AccessoryKind.Bh222, DeviceViewModelFamily.ClassicAudio)]
    [InlineData(AccessoryKind.JblPlayUp, DeviceViewModelFamily.ClassicAudio)]
    [InlineData(AccessoryKind.JblPowerUp, DeviceViewModelFamily.ClassicAudio)]
    [InlineData(AccessoryKind.W820Bt, DeviceViewModelFamily.ClassicAudio)]
    [InlineData(AccessoryKind.Dt910, DeviceViewModelFamily.Generic)]
    [InlineData(AccessoryKind.Cr200, DeviceViewModelFamily.Generic)]
    [InlineData(AccessoryKind.Unknown, DeviceViewModelFamily.Generic)]
    [InlineData(AccessoryKind.JblPortable, DeviceViewModelFamily.JblControl)]
    [InlineData(AccessoryKind.JblPartyBox, DeviceViewModelFamily.JblControl)]
    [InlineData(AccessoryKind.JblHeadphones, DeviceViewModelFamily.JblControl)]
    [InlineData(AccessoryKind.PairFreeHeadset, DeviceViewModelFamily.PairFreeHeadset)]
    public void Catalog_maps_each_accessory_kind_to_its_view_model_family(
        AccessoryKind kind,
        DeviceViewModelFamily family)
    {
        Assert.Equal(family, DeviceViewModelCatalog.For(kind));
    }

    [Fact]
    public void Page_factory_returns_the_concrete_page_view_model_for_the_device()
    {
        var factory = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "DevicePageViewModelFactory.cs"));

        Assert.Contains("DeviceViewModelCatalog.For", factory);
        Assert.Contains("new SurfaceAccessoryPageViewModel", factory);
        Assert.Contains("new TreasureTagPageViewModel", factory);
        Assert.Contains("new WirelessChargerPageViewModel", factory);
        Assert.Contains("new ClassicAudioPageViewModel", factory);
        Assert.Contains("new JblControlPageViewModel", factory);
        Assert.Contains("new PairFreeHeadsetPageViewModel", factory);
        Assert.Contains("new GenericDevicePageViewModel", factory);
        Assert.DoesNotContain("return new DevicePageViewModel(", factory);
    }

    [Fact]
    public void Detail_factory_returns_the_concrete_detail_view_model_for_the_device()
    {
        var factory = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", "DeviceDetailViewModelFactory.cs"));

        Assert.Contains("DeviceViewModelCatalog.For", factory);
        Assert.Contains("new SurfaceAccessoryDetailViewModel", factory);
        Assert.Contains("new TreasureTagDetailViewModel", factory);
        Assert.Contains("new WirelessChargerDetailViewModel", factory);
        Assert.Contains("new ClassicAudioDetailViewModel", factory);
        Assert.Contains("new JblControlDetailViewModel", factory);
        Assert.Contains("new PairFreeHeadsetDetailViewModel", factory);
        Assert.Contains("new GenericDeviceDetailViewModel", factory);
        Assert.DoesNotContain("new DeviceDetailViewModel(", factory);
    }

    [Fact]
    public void Child_detail_view_models_proxy_common_load_to_the_parent()
    {
        foreach (var fileName in new[]
        {
            "SurfaceAccessoryDetailViewModel.cs",
            "TreasureTagDetailViewModel.cs",
            "WirelessChargerDetailViewModel.cs",
            "ClassicAudioDetailViewModel.cs",
            "JblControlDetailViewModel.cs",
            "PairFreeHeadsetDetailViewModel.cs",
            "GenericDeviceDetailViewModel.cs"
        })
        {
            var source = File.ReadAllText(Path.Combine(FindUwpRoot(), "ViewModels", fileName));
            Assert.Contains(": DeviceDetailViewModel", source);
            Assert.Contains("LoadFromParentAsync", source);
            Assert.Contains("base.LoadAsync", source);
        }
    }

    [Fact]
    public void Detail_page_asks_the_factory_for_the_device_detail_view_model()
    {
        var page = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DeviceDetailPage.xaml.cs"));

        Assert.Contains("DeviceDetailViewModelFactory", page);
        Assert.DoesNotContain("GetRequiredService<DeviceDetailViewModel>()", page);
    }

    private static string FindUwpRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "src", "NokiaGadgets.Uwp");
            if (Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException("NokiaGadgets.Uwp folder was not found.");
    }
}
