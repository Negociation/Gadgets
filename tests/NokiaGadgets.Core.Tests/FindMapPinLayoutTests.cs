using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class FindMapPinLayoutTests
{
    [Fact]
    public void Pin_uses_a_fainter_accent_halo_and_a_darker_inner_disc_that_is_not_fully_opaque()
    {
        Assert.True(FindMapPinLayout.OuterDiameter > FindMapPinLayout.InnerDiameter);
        Assert.True(FindMapPinLayout.InnerDiameter > FindMapPinLayout.ImageSize);
        Assert.True(FindMapPinLayout.OuterOpacity < FindMapPinLayout.InnerOpacity);
        Assert.True(FindMapPinLayout.InnerOpacity < 1);
        Assert.Equal("#FF1F1F1F", FindMapPinLayout.InnerFill);
        Assert.True(FindMapPinLayout.ImageSize >= 44);
    }

    [Fact]
    public void Find_map_stays_compact_on_minimal_width_and_grows_taller_above_800()
    {
        Assert.Equal(OsmTilePreview.CompactHeight, OsmTilePreview.HeightFor(500));
        Assert.Equal(OsmTilePreview.CompactHeight, OsmTilePreview.HeightFor(800));
        Assert.Equal(OsmTilePreview.WideHeight, OsmTilePreview.HeightFor(801));
        Assert.True(OsmTilePreview.CompactHeight >= 180);
        Assert.True(OsmTilePreview.WideHeight > OsmTilePreview.CompactHeight);
        Assert.True(FindMapPinLayout.OuterDiameter < OsmTilePreview.CompactHeight);
    }

    [Fact]
    public void Every_mapped_find_glyph_is_packaged_with_the_uwp_app()
    {
        var findRoot = Path.Combine(FindUwpRoot(), "Assets", "Devices", "Find");
        foreach (var fileName in FindMapPinIcon.PackagedFileNames)
        {
            Assert.True(File.Exists(Path.Combine(findRoot, fileName)), fileName);
        }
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
