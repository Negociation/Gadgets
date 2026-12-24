using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class WizardLayoutTests
{
    [Theory]
    [InlineData(AccessoryKind.WirelessCharger)]
    [InlineData(AccessoryKind.Bh121)]
    [InlineData(AccessoryKind.TreasureTag)]
    public void Extended_wizard_places_the_icon_before_the_text_sessions(AccessoryKind kind)
    {
        var layout = WizardLayout.For(kind, windowWidth: 1200);

        Assert.True(layout.IsExtended);
        Assert.Equal(0, layout.ImageColumn);
        Assert.Equal(1, layout.TextColumn);
    }

    [Theory]
    [InlineData(320)]
    [InlineData(800)]
    public void Compact_wizard_keeps_the_stacked_icon_and_sessions(double windowWidth)
    {
        var layout = WizardLayout.For(AccessoryKind.WirelessCharger, windowWidth);

        Assert.False(layout.IsExtended);
        Assert.False(layout.PinsImageToScreenCorner);
    }

    [Fact]
    public void Extended_dt903_wizard_pins_the_charger_art_to_the_left_edge()
    {
        var layout = WizardLayout.For(AccessoryKind.WirelessCharger, windowWidth: 1200);

        Assert.True(layout.PinsImageToScreenCorner);
        Assert.Equal(65d / 832d, layout.ImageBottomInsetRatio, 5);
    }

    [Theory]
    [InlineData(501)]
    [InlineData(720)]
    [InlineData(1200)]
    public void Dt903_wizard_icon_keeps_50px_bottom_margin_above_500px(double windowWidth)
    {
        var layout = WizardLayout.For(AccessoryKind.WirelessCharger, windowWidth);

        Assert.Equal(50, layout.ImageBottomMargin);
    }

    [Theory]
    [InlineData(320)]
    [InlineData(500)]
    public void Dt903_wizard_icon_keeps_the_compact_bottom_margin_up_to_500px(double windowWidth)
    {
        var layout = WizardLayout.For(AccessoryKind.WirelessCharger, windowWidth);

        Assert.Equal(16, layout.ImageBottomMargin);
    }

    [Theory]
    [InlineData(AccessoryKind.Bh121, 720)]
    [InlineData(AccessoryKind.Bh121, 1200)]
    [InlineData(AccessoryKind.TreasureTag, 1200)]
    public void Other_wizard_icons_keep_their_existing_bottom_margin(AccessoryKind kind, double windowWidth)
    {
        var layout = WizardLayout.For(kind, windowWidth);

        Assert.Equal(layout.IsExtended ? 0 : 16, layout.ImageBottomMargin);
    }

    [Theory]
    [InlineData(AccessoryKind.Bh121)]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.Md12)]
    public void Extended_non_charger_wizard_keeps_the_icon_inside_the_padded_column(AccessoryKind kind)
    {
        var layout = WizardLayout.For(kind, windowWidth: 1200);

        Assert.False(layout.PinsImageToScreenCorner);
        Assert.Equal(0, layout.ImageBottomInsetRatio);
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.TreasureTagMini)]
    [InlineData(AccessoryKind.Valora)]
    public void Extended_treasure_tag_wizard_centers_the_side_icon_with_a_maximum_size(AccessoryKind kind)
    {
        var layout = WizardLayout.For(kind, windowWidth: 1200);

        Assert.True(layout.IsExtended);
        Assert.False(layout.MaximizesSideImage);
        Assert.True(layout.CentersSideImage);
        Assert.Equal(360, layout.SideImageMaxSize);
        Assert.False(layout.PinsImageToScreenCorner);
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTag, 720)]
    [InlineData(AccessoryKind.Bh121, 1200)]
    [InlineData(AccessoryKind.WirelessCharger, 1200)]
    public void Other_wizard_layouts_keep_the_existing_side_icon_size(AccessoryKind kind, double windowWidth)
    {
        var layout = WizardLayout.For(kind, windowWidth);

        Assert.False(layout.MaximizesSideImage);
    }
}
