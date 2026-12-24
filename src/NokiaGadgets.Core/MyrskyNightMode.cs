namespace NokiaGadgets.Core;

public static class MyrskyNightMode
{
    public static bool IsActive(DateTime now, TimeSpan start, TimeSpan end)
    {
        if (end == start)
        {
            return true;
        }

        if (end < start)
        {
            return now.TimeOfDay <= end || now.TimeOfDay >= start;
        }

        return now.TimeOfDay >= start && now.TimeOfDay <= end;
    }

    public static int ResolveActiveLevel(
        DateTime now,
        int dayBrightness,
        int nightBrightness,
        TimeSpan start,
        TimeSpan end)
    {
        return IsActive(now, start, end) ? nightBrightness : dayBrightness;
    }
}
