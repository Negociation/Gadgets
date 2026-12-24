namespace NokiaGadgets.Core;

public static class JblEqGraph
{
    public const int MaxGraphWidth = 800;
    public const string AdvancedGlyph = "\uE9D2";
    public const int SampleCount = 64;

    public static IReadOnlyList<JblEqGraphPoint> Sample(JblEqFamily family, float[] gains)
    {
        var points = new List<JblEqGraphPoint>(SampleCount);
        var bands = BandsFor(family, gains);
        for (var index = 0; index < SampleCount; index++)
        {
            var x = index / (double)(SampleCount - 1);
            var frequency = 20 * Math.Pow(1000, x);
            var db = CombinedGain(frequency, bands);
            var y = 0.5 - JblMath.Clamp(db, -12, 12) / 24.0;
            points.Add(new JblEqGraphPoint(x, y));
        }

        return points;
    }

    private static JblEqBand[] BandsFor(JblEqFamily family, float[] gains)
    {
        if (family is JblEqFamily.LegacyParametric or JblEqFamily.Protocol4Parametric or JblEqFamily.Protocol4Quantized)
        {
            return JblPortableEq.ParametricShape
                .Select((band, index) => band with { Gain = index < gains.Length ? gains[index] : 0 })
                .ToArray();
        }

        if (family == JblEqFamily.LegacyLevels)
        {
            float[] frequencies = { 100, 1000, 2000, 7000, 10000 };
            return frequencies
                .Select((frequency, index) => new JblEqBand(1, frequency, index < gains.Length ? gains[index] : 0, 1))
                .ToArray();
        }

        float[] simple = { 100, 1000, 8000 };
        return simple
            .Select((frequency, index) => new JblEqBand(
                (byte)(index == 0 ? 0 : index == 2 ? 2 : 1),
                frequency,
                ScaleGain(family, index < gains.Length ? gains[index] : 0),
                index == 1 ? 1f : 0.707f))
            .ToArray();
    }

    private static float ScaleGain(JblEqFamily family, float gain)
    {
        return family == JblEqFamily.PartyBoxSimple ? gain * 3 : gain;
    }

    private static double CombinedGain(double frequency, JblEqBand[] bands)
    {
        return bands.Sum(band => BiquadGain(frequency, band));
    }

    private static double BiquadGain(double frequency, JblEqBand band)
    {
        const double sampleRate = 48000;
        var a = Math.Pow(10, band.Gain / 40.0);
        var w0 = 2 * Math.PI * band.Frequency / sampleRate;
        var alpha = Math.Sin(w0) / (2 * band.Q);
        var c = Math.Cos(w0);
        double b0, b1, b2, a0, a1, a2;
        switch (band.Type)
        {
            case 0:
                var shelf = 2 * Math.Sqrt(a) * alpha;
                b0 = a * ((a + 1) - (a - 1) * c + shelf);
                b1 = 2 * a * ((a - 1) - (a + 1) * c);
                b2 = a * ((a + 1) - (a - 1) * c - shelf);
                a0 = (a + 1) + (a - 1) * c + shelf;
                a1 = -2 * ((a - 1) + (a + 1) * c);
                a2 = (a + 1) + (a - 1) * c - shelf;
                break;
            case 2:
                var high = 2 * Math.Sqrt(a) * alpha;
                b0 = a * ((a + 1) + (a - 1) * c + high);
                b1 = -2 * a * ((a - 1) + (a + 1) * c);
                b2 = a * ((a + 1) + (a - 1) * c - high);
                a0 = (a + 1) - (a - 1) * c + high;
                a1 = 2 * ((a - 1) - (a + 1) * c);
                a2 = (a + 1) - (a - 1) * c - high;
                break;
            default:
                b0 = 1 + alpha * a;
                b1 = -2 * c;
                b2 = 1 - alpha * a;
                a0 = 1 + alpha / a;
                a1 = -2 * c;
                a2 = 1 - alpha / a;
                break;
        }

        var w = 2 * Math.PI * frequency / sampleRate;
        var nr = b0 + b1 * Math.Cos(w) + b2 * Math.Cos(2 * w);
        var ni = -(b1 * Math.Sin(w) + b2 * Math.Sin(2 * w));
        var dr = a0 + a1 * Math.Cos(w) + a2 * Math.Cos(2 * w);
        var di = -(a1 * Math.Sin(w) + a2 * Math.Sin(2 * w));
        var magnitude = (nr * nr + ni * ni) / (dr * dr + di * di);
        return 10 * Math.Log10(Math.Max(magnitude, 1e-12));
    }
}
