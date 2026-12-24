namespace NokiaGadgets.Core;

public static class SurfacePenPressureHid
{
    public static byte[] CreateSetReport(byte reportId, int curve)
    {
        var clamped = SurfacePenPressureCurve.Clamp(curve);
        if (curve != clamped)
        {
            throw new ArgumentOutOfRangeException(nameof(curve), curve, "Pen pressure curve must be between 1 and 12.");
        }

        return new[] { reportId, (byte)clamped };
    }

    public static int ParseCurve(byte[] report)
    {
        if (report is null || report.Length < 2)
        {
            return SurfacePenPressureCurve.DefaultLevel;
        }

        return SurfacePenPressureCurve.Clamp(report[1]);
    }
}
