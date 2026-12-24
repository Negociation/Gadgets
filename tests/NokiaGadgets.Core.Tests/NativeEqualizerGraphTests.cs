using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NativeEqualizerGraphTests
{
    [Fact]
    public void Native_equaliser_uses_the_seven_lumia_bands_and_twelve_db_range()
    {
        Assert.Equal(new[] { 50f, 150f, 350f, 700f, 1800f, 3500f, 7000f }, NativeEqualizerGraph.NativeFrequencies);
        Assert.Equal(-12, NativeEqualizerGraph.NativeMinimumDb);
        Assert.Equal(12, NativeEqualizerGraph.NativeMaximumDb);
        Assert.Equal(800, NativeEqualizerGraph.MaxGraphWidth);
        Assert.Equal(24, NativeEqualizerGraph.TickCount);
    }

    [Fact]
    public void Flat_curve_sits_on_the_zero_db_line()
    {
        var layout = NativeEqualizerGraph.Layout(
            new[] { 0f, 0f, 0f, 0f, 0f, 0f, 0f },
            -6,
            6,
            new[] { 125f, 250f, 500f, 1000f, 2000f, 4000f, 8000f },
            700,
            220);

        Assert.Equal(7, layout.Columns.Count);
        Assert.All(layout.Curve, point => Assert.Equal(layout.ZeroY, point.Y, 3));
        Assert.Equal("+6", layout.MaxLabel);
        Assert.Equal("-6", layout.MinLabel);
    }

    [Fact]
    public void Boost_and_cut_move_the_connected_line_to_the_edges()
    {
        var layout = NativeEqualizerGraph.Layout(
            new[] { 6f, -6f, 0f },
            -6,
            6,
            new[] { 100f, 1000f, 8000f },
            600,
            200);

        Assert.True(layout.Curve[0].Y < layout.ZeroY);
        Assert.True(layout.Curve[1].Y > layout.ZeroY);
        Assert.Equal(layout.ZeroY, layout.Curve[2].Y, 3);
        Assert.Equal(3, layout.Columns.Count);
        Assert.Equal("100", layout.Columns[0].FrequencyLabel);
        Assert.Equal("1000", layout.Columns[1].FrequencyLabel);
        Assert.Equal("8000", layout.Columns[2].FrequencyLabel);
    }

    [Theory]
    [InlineData(JblEqFamily.LegacySimple, 3)]
    [InlineData(JblEqFamily.PartyBoxSimple, 3)]
    [InlineData(JblEqFamily.LegacyLevels, 5)]
    [InlineData(JblEqFamily.LegacyParametric, 7)]
    public void Every_equalizer_family_gets_one_native_column_per_band(JblEqFamily family, int bands)
    {
        var gains = new float[bands];
        var layout = NativeEqualizerGraph.LayoutForFamily(family, gains, 640, 220);

        Assert.Equal(bands, layout.Columns.Count);
        Assert.Equal(bands, layout.Curve.Count);
        Assert.Equal(bands * NativeEqualizerGraph.TickCount, layout.Ticks.Count);
    }

    [Fact]
    public void Pointer_on_the_graph_selects_the_band_and_gain()
    {
        var layout = NativeEqualizerGraph.Layout(
            new[] { 0f, 0f, 0f },
            -6,
            6,
            new[] { 100f, 1000f, 8000f },
            600,
            200);

        Assert.Equal(0, NativeEqualizerGraph.BandIndexFromX(layout, layout.Columns[0].CenterX));
        Assert.Equal(2, NativeEqualizerGraph.BandIndexFromX(layout, layout.Columns[2].CenterX));
        Assert.Equal(6, NativeEqualizerGraph.GainFromY(layout, layout.PlotTop), 3);
        Assert.Equal(-6, NativeEqualizerGraph.GainFromY(layout, layout.PlotBottom), 3);
        Assert.Equal(0, NativeEqualizerGraph.GainFromY(layout, layout.ZeroY), 3);
    }

    [Fact]
    public void Lit_ticks_follow_the_band_gain_away_from_zero()
    {
        var layout = NativeEqualizerGraph.Layout(
            new[] { 6f, 0f },
            -6,
            6,
            new[] { 100f, 1000f },
            400,
            200);

        var boosted = layout.Ticks.Where(tick => tick.BandIndex == 0).ToArray();
        var flat = layout.Ticks.Where(tick => tick.BandIndex == 1).ToArray();

        Assert.Contains(boosted, tick => tick.IsLit);
        Assert.DoesNotContain(flat, tick => tick.IsLit);
        Assert.All(boosted.Where(tick => tick.IsLit), tick => Assert.True(tick.Y + tick.Height <= layout.ZeroY + 0.01 || tick.Y >= layout.ZeroY - 0.01));
    }
}
