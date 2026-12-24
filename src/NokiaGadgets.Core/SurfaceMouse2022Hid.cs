namespace NokiaGadgets.Core;

public static class SurfaceMouse2022Hid
{
    public const int MinimumDpi = 400;
    public const int MaximumDpi = 2400;
    public const int DpiStep = 200;
    public const int DefaultDpi = 1000;

    public static byte[] CreateGetDpiReport()
    {
        return new byte[] { 36, 23, 1, 0 };
    }

    public static byte[] CreateSetDpiReport(int dpi)
    {
        var clamped = ClampDpi(dpi);
        return new byte[]
        {
            36,
            22,
            3,
            0,
            (byte)(clamped & 0xFF),
            (byte)((clamped >> 8) & 0xFF)
        };
    }

    public static int ParseDpi(byte[] report)
    {
        if (report is null || report.Length < 7 || report[2] != 0 || report[3] != 3 || report[4] != 0)
        {
            throw new InvalidOperationException("Unexpected Surface Mouse DPI response.");
        }

        return (report[6] << 8) | report[5];
    }

    public static byte[] CreateGetWheelReport()
    {
        return new byte[] { 36, 11, 1, 0 };
    }

    public static byte[] CreateSetWheelReport(bool reverse)
    {
        return new byte[] { 36, 10, 2, 0, reverse ? (byte)1 : (byte)0 };
    }

    public static bool ParseReverseWheel(byte[] report)
    {
        return report is { Length: >= 6 }
            && report[2] == 0
            && report[3] == 2
            && report[4] == 0
            && report[5] != 0;
    }

    public static int ClampDpi(int dpi)
    {
        if (dpi < MinimumDpi)
        {
            return MinimumDpi;
        }

        if (dpi > MaximumDpi)
        {
            return MaximumDpi;
        }

        var stepped = MinimumDpi + ((dpi - MinimumDpi) / DpiStep) * DpiStep;
        return stepped;
    }
}
