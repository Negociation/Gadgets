namespace NokiaGadgets.Core;

public static class BatteryCurve
{
    private static readonly (int Millivolts, int Percent)[] Points =
    {
        (3500, 0),
        (3600, 10),
        (3720, 20),
        (3780, 30),
        (3810, 40),
        (3840, 50),
        (3880, 60),
        (3940, 70),
        (4000, 80),
        (4090, 90),
        (4200, 100)
    };

    public static int ToPercent(int millivolts)
    {
        if (millivolts <= Points[0].Millivolts)
        {
            return 0;
        }

        if (millivolts >= Points[Points.Length - 1].Millivolts)
        {
            return 100;
        }

        for (var index = 1; index < Points.Length; index++)
        {
            var previous = Points[index - 1];
            var current = Points[index];
            if (millivolts > current.Millivolts)
            {
                continue;
            }

            var span = current.Millivolts - previous.Millivolts;
            var offset = millivolts - previous.Millivolts;
            var percentSpan = current.Percent - previous.Percent;
            return previous.Percent + (int)Math.Round(offset * (double)percentSpan / span);
        }

        return 100;
    }
}
