namespace NokiaGadgets.Core;

public readonly struct DeviceHeroScrollState
{
    public DeviceHeroScrollState(double heroOpacity, double barOpacity, bool barVisible)
    {
        HeroOpacity = heroOpacity;
        BarOpacity = barOpacity;
        BarVisible = barVisible;
    }

    public double HeroOpacity { get; }

    public double BarOpacity { get; }

    public bool BarVisible { get; }
}

public static class DeviceHeroScroll
{
    public const double CompactTopGap = 20;

    public const double OverviewMinimumBottomPadding = 24;

    public static double SectionScrollPaddingTop(double barHeight)
    {
        return barHeight + CompactTopGap;
    }

    public static double OverviewBottomPadding(double heroHeight)
    {
        return OverviewMinimumBottomPadding;
    }

    public static double OverviewContentPaddingTop(bool barVisible, double barHeight, double restingTopPadding)
    {
        if (!barVisible || barHeight <= 0)
        {
            return restingTopPadding;
        }

        return Math.Max(restingTopPadding, barHeight);
    }

    public static DeviceHeroScrollState ForOverview(double verticalOffset, double fadeDistance, double scrollableHeight)
    {
        var scrolled = verticalOffset > 0 && scrollableHeight > 0;
        if (!scrolled)
        {
            return new DeviceHeroScrollState(1, 0, false);
        }

        var progress = SmoothProgress(verticalOffset, fadeDistance);
        var atBottom = verticalOffset >= scrollableHeight - 1;
        var barOpacity = atBottom ? 1 : progress;
        return new DeviceHeroScrollState(1 - progress, barOpacity, true);
    }

    private static double SmoothProgress(double verticalOffset, double fadeDistance)
    {
        if (fadeDistance <= 0)
        {
            return 1;
        }

        var linear = verticalOffset / fadeDistance;
        if (linear <= 0)
        {
            return 0;
        }

        if (linear >= 1)
        {
            return 1;
        }

        return linear * linear * (3 - (2 * linear));
    }

    public static DeviceHeroScrollState ForSection()
    {
        return new DeviceHeroScrollState(0, 1, true);
    }
}
