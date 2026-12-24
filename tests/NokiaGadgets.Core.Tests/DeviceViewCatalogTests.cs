using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceViewCatalogTests
{
    [Theory]
    [InlineData(AccessoryKind.SurfaceSlimPen2, DeviceViewFamily.SurfacePen, "SurfacePen")]
    [InlineData(AccessoryKind.SurfaceSlimPen, DeviceViewFamily.SurfacePen, "SurfacePen")]
    [InlineData(AccessoryKind.SurfacePen, DeviceViewFamily.SurfacePen, "SurfacePen")]
    [InlineData(AccessoryKind.SurfaceHub2Pen, DeviceViewFamily.SurfacePen, "SurfacePen")]
    [InlineData(AccessoryKind.SurfaceArcMouse, DeviceViewFamily.SurfaceMouse, "SurfaceMouse")]
    [InlineData(AccessoryKind.SurfacePrecisionMouse, DeviceViewFamily.SurfaceMouse, "SurfaceMouse")]
    [InlineData(AccessoryKind.SurfaceMobileMouse, DeviceViewFamily.SurfaceMouse, "SurfaceMouse")]
    [InlineData(AccessoryKind.SurfaceMouse, DeviceViewFamily.SurfaceMouse, "SurfaceMouse")]
    [InlineData(AccessoryKind.SurfaceKeyboard, DeviceViewFamily.SurfaceKeyboard, "SurfaceKeyboard")]
    [InlineData(AccessoryKind.SurfaceErgonomicKeyboard, DeviceViewFamily.SurfaceKeyboard, "SurfaceKeyboard")]
    [InlineData(AccessoryKind.SurfaceKeyboardFingerprint, DeviceViewFamily.SurfaceKeyboard, "SurfaceKeyboard")]
    [InlineData(AccessoryKind.TreasureTag, DeviceViewFamily.TreasureTag, "TreasureTag")]
    [InlineData(AccessoryKind.Valora, DeviceViewFamily.TreasureTag, "TreasureTag")]
    [InlineData(AccessoryKind.WirelessCharger, DeviceViewFamily.WirelessCharger, "WirelessCharger")]
    [InlineData(AccessoryKind.Bh121, DeviceViewFamily.ClassicAudio, "ClassicAudio")]
    [InlineData(AccessoryKind.JblPortable, DeviceViewFamily.JblControl, "JblControl")]
    [InlineData(AccessoryKind.PairFreeHeadset, DeviceViewFamily.PairFreeHeadset, "PairFreeHeadset")]
    [InlineData(AccessoryKind.Unknown, DeviceViewFamily.Generic, "Generic")]
    [InlineData(AccessoryKind.Dt910, DeviceViewFamily.Generic, "Generic")]
    public void Catalog_maps_each_kind_to_a_family_folder(
        AccessoryKind kind,
        DeviceViewFamily family,
        string folder)
    {
        Assert.Equal(family, DeviceViewCatalog.For(kind));
        Assert.Equal(folder, DeviceViewCatalog.FolderName(family));
        Assert.Equal("Views/" + folder, DeviceViewCatalog.FolderPath(kind));
    }

    [Fact]
    public void Host_page_loads_the_family_customize_view()
    {
        var page = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DeviceDetailPage.xaml"));
        var code = File.ReadAllText(Path.Combine(FindUwpRoot(), "Views", "DeviceDetailPage.xaml.cs"));

        Assert.Contains("x:Name=\"FamilyCustomizeHost\"", page);
        Assert.Contains("DeviceViewCatalog.For", code);
        Assert.Contains("DeviceCustomizeViewFactory.Create", code);
    }

    [Theory]
    [InlineData("Generic")]
    [InlineData("SurfacePen")]
    [InlineData("SurfaceMouse")]
    [InlineData("SurfaceKeyboard")]
    [InlineData("TreasureTag")]
    [InlineData("WirelessCharger")]
    [InlineData("ClassicAudio")]
    [InlineData("JblControl")]
    [InlineData("PairFreeHeadset")]
    public void Each_family_has_a_customize_view_folder(string folder)
    {
        var root = Path.Combine(FindUwpRoot(), "Views", folder);
        Assert.True(Directory.Exists(root), root);
        Assert.True(File.Exists(Path.Combine(root, folder + "CustomizeView.xaml")), folder);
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
