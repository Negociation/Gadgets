namespace NokiaGadgets.Core;

public static class DeviceOptionListLayout
{
    public static double UnconstrainedMeasureHeight => double.NaN;

    public static double ResolveHeight(double previousHeight, double contentHeight, double availableHeight)
    {
        if (contentHeight <= 0)
        {
            return previousHeight;
        }

        return contentHeight;
    }

    public static double ResolveContentHeight(double measuredContentHeight, double extentHeight)
    {
        if (measuredContentHeight > 0)
        {
            return measuredContentHeight;
        }

        return 0;
    }

    public static bool ShouldAssignHeight(double currentHeight, double contentHeight)
    {
        if (contentHeight <= 0)
        {
            return false;
        }

        return double.IsNaN(currentHeight) || System.Math.Abs(currentHeight - contentHeight) > 1;
    }
}
