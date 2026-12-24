using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class WizardBusyLayoutTests
{
    [Fact]
    public void Wizard_busy_ring_is_fifty_pixels()
    {
        Assert.Equal(50, WizardBusyLayout.RingSize);
    }

    [Theory]
    [InlineData(320)]
    [InlineData(499)]
    [InlineData(500)]
    [InlineData(800)]
    public void Compact_wizard_places_the_busy_ring_below_the_icon(double windowWidth)
    {
        Assert.Equal(WizardBusyRingPlacement.BelowIcon, WizardBusyLayout.PlacementFor(windowWidth));
    }

    [Fact]
    public void Minimum_desktop_window_keeps_the_busy_ring_below_the_icon()
    {
        Assert.Equal(
            WizardBusyRingPlacement.BelowIcon,
            WizardBusyLayout.PlacementFor(ShellLayout.MinWindowWidth));
    }

    [Theory]
    [InlineData(801)]
    [InlineData(1200)]
    public void Extended_wizard_places_the_busy_ring_in_the_right_form(double windowWidth)
    {
        Assert.Equal(WizardBusyRingPlacement.RightForm, WizardBusyLayout.PlacementFor(windowWidth));
    }

    [Theory]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.TreasureTagMini)]
    public void Compact_treasure_tag_busy_ring_adds_20px_below_the_icon(AccessoryKind kind)
    {
        Assert.Equal(28, WizardBusyLayout.CompactBusyRingTopMargin(kind));
        Assert.Equal(44, WizardLayout.CompactImageBottomMargin + WizardBusyLayout.CompactBusyRingTopMargin(kind));
    }

    [Theory]
    [InlineData(AccessoryKind.Bh121)]
    [InlineData(AccessoryKind.WirelessCharger)]
    [InlineData(AccessoryKind.Valora)]
    public void Other_compact_busy_rings_keep_the_existing_gap_below_the_icon(AccessoryKind kind)
    {
        Assert.Equal(8, WizardBusyLayout.CompactBusyRingTopMargin(kind));
    }
}
