namespace NokiaGadgets.Core;

public readonly record struct NativeEqTick(int BandIndex, double X, double Y, double Width, double Height, bool IsLit);

public readonly record struct NativeEqColumn(int Index, double CenterX, double GainY, string FrequencyLabel);

public sealed class NativeEqLayout
{
    public NativeEqLayout(
        IReadOnlyList<NativeEqTick> ticks,
        IReadOnlyList<NativeEqColumn> columns,
        IReadOnlyList<JblEqGraphPoint> curve,
        string maxLabel,
        string minLabel,
        double plotLeft,
        double plotRight,
        double plotTop,
        double plotBottom,
        double zeroY,
        float minimumGain,
        float maximumGain)
    {
        Ticks = ticks;
        Columns = columns;
        Curve = curve;
        MaxLabel = maxLabel;
        MinLabel = minLabel;
        PlotLeft = plotLeft;
        PlotRight = plotRight;
        PlotTop = plotTop;
        PlotBottom = plotBottom;
        ZeroY = zeroY;
        MinimumGain = minimumGain;
        MaximumGain = maximumGain;
    }

    public IReadOnlyList<NativeEqTick> Ticks { get; }

    public IReadOnlyList<NativeEqColumn> Columns { get; }

    public IReadOnlyList<JblEqGraphPoint> Curve { get; }

    public string MaxLabel { get; }

    public string MinLabel { get; }

    public double PlotLeft { get; }

    public double PlotRight { get; }

    public double PlotTop { get; }

    public double PlotBottom { get; }

    public double ZeroY { get; }

    public float MinimumGain { get; }

    public float MaximumGain { get; }
}

public static class NativeEqualizerGraph
{
    public const int MaxGraphWidth = 800;
    public const int GraphHeight = 220;
    public const int TickCount = 24;
    public const int NativeMinimumDb = -12;
    public const int NativeMaximumDb = 12;
    public const string AdvancedGlyph = "\uE9D2";

    public static IReadOnlyList<float> NativeFrequencies { get; } = new[] { 50f, 150f, 350f, 700f, 1800f, 3500f, 7000f };

    public static NativeEqLayout LayoutForFamily(JblEqFamily family, float[] gains, double width, double height)
    {
        var bands = JblSpeakerCatalog.BandCount(family);
        var values = new float[bands];
        for (var index = 0; index < bands; index++)
        {
            values[index] = index < gains.Length ? gains[index] : 0;
        }

        var minimum = bands == 0
            ? 0
            : Enumerable.Range(0, bands).Min(index => JblSpeakerCatalog.MinimumGain(family, index));
        return Layout(values, minimum, JblSpeakerCatalog.MaximumGain(family), FrequenciesFor(family), width, height);
    }

    public static NativeEqLayout Layout(
        float[] gains,
        float minimumGain,
        float maximumGain,
        IReadOnlyList<float> frequencies,
        double width,
        double height)
    {
        var bandCount = Math.Max(gains.Length, 1);
        var plotLeft = 44d;
        var plotRight = Math.Max(plotLeft + 1, width - 12);
        var plotTop = 18d;
        var plotBottom = Math.Max(plotTop + 1, height - 36);
        var range = Math.Max(0.001f, maximumGain - minimumGain);
        var zeroY = GainToY(0, minimumGain, maximumGain, plotTop, plotBottom, range);
        var columns = new NativeEqColumn[bandCount];
        var curve = new JblEqGraphPoint[bandCount];
        var ticks = new List<NativeEqTick>(bandCount * TickCount);
        var slot = (plotRight - plotLeft) / bandCount;
        var tickWidth = Math.Max(10, slot * 0.42);
        var tickHeight = Math.Max(2, (plotBottom - plotTop) / (TickCount + 8));

        for (var band = 0; band < bandCount; band++)
        {
            var gain = band < gains.Length ? JblMath.Clamp(gains[band], minimumGain, maximumGain) : 0;
            var centerX = plotLeft + slot * (band + 0.5);
            var gainY = GainToY(gain, minimumGain, maximumGain, plotTop, plotBottom, range);
            var frequency = band < frequencies.Count ? frequencies[band] : 0;
            columns[band] = new NativeEqColumn(band, centerX, gainY, FormatFrequency(frequency));
            curve[band] = new JblEqGraphPoint(centerX, gainY);

            for (var step = 0; step < TickCount; step++)
            {
                var stepGain = maximumGain - range * ((step + 0.5f) / TickCount);
                var tickY = GainToY(stepGain, minimumGain, maximumGain, plotTop, plotBottom, range) - tickHeight / 2;
                var lit = IsLit(stepGain, gain);
                ticks.Add(new NativeEqTick(band, centerX - tickWidth / 2, tickY, tickWidth, tickHeight, lit));
            }
        }

        return new NativeEqLayout(
            ticks,
            columns,
            curve,
            FormatGain(maximumGain),
            FormatGain(minimumGain),
            plotLeft,
            plotRight,
            plotTop,
            plotBottom,
            zeroY,
            minimumGain,
            maximumGain);
    }

    public static int BandIndexFromX(NativeEqLayout layout, double x)
    {
        var best = 0;
        var bestDistance = double.MaxValue;
        for (var index = 0; index < layout.Columns.Count; index++)
        {
            var distance = Math.Abs(layout.Columns[index].CenterX - x);
            if (distance < bestDistance)
            {
                best = index;
                bestDistance = distance;
            }
        }

        return best;
    }

    public static float GainFromY(NativeEqLayout layout, double y)
    {
        var clamped = Math.Min(layout.PlotBottom, Math.Max(layout.PlotTop, y));
        var span = layout.PlotBottom - layout.PlotTop;
        var ratio = span <= 0 ? 0 : (layout.PlotBottom - clamped) / span;
        return (float)(layout.MinimumGain + (layout.MaximumGain - layout.MinimumGain) * ratio);
    }

    public static float[] FrequenciesFor(JblEqFamily family)
    {
        if (family is JblEqFamily.LegacyParametric or JblEqFamily.Protocol4Parametric or JblEqFamily.Protocol4Quantized)
        {
            return JblPortableEq.ParametricShape.Select(band => band.Frequency).ToArray();
        }

        if (family == JblEqFamily.LegacyLevels)
        {
            return new[] { 100f, 1000f, 2000f, 7000f, 10000f };
        }

        return new[] { 100f, 1000f, 8000f };
    }

    private static bool IsLit(float stepGain, float bandGain)
    {
        if (Math.Abs(bandGain) < 0.05f)
        {
            return false;
        }

        return bandGain > 0
            ? stepGain > 0 && stepGain <= bandGain + 0.05f
            : stepGain < 0 && stepGain >= bandGain - 0.05f;
    }

    private static double GainToY(float gain, float minimumGain, float maximumGain, double plotTop, double plotBottom, float range)
    {
        var ratio = (gain - minimumGain) / range;
        return plotBottom - ratio * (plotBottom - plotTop);
    }

    private static string FormatFrequency(float frequency)
    {
        return ((int)Math.Round(frequency)).ToString(System.Globalization.CultureInfo.InvariantCulture);
    }

    private static string FormatGain(float gain)
    {
        var rounded = (int)Math.Round(gain);
        return rounded > 0 ? "+" + rounded : rounded.ToString(System.Globalization.CultureInfo.InvariantCulture);
    }
}
