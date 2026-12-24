namespace NokiaGadgets.Core;

public static class JblPortableCatalog
{
    public static IReadOnlyList<string> Models { get; } = new[]
    {
        "JBL Charge Essential 3 SE",
        "JBL Flip Essential 3 SE",
        "JBL Go 4 Duo (L)",
        "JBL Go 4 Duo (R)",
        "JBL Boombox 2",
        "JBL Boombox 3",
        "JBL Boombox 4",
        "JBL Charge 3",
        "JBL Charge 4",
        "JBL Charge 5",
        "JBL Charge 6",
        "JBL Xtreme 2",
        "JBL Xtreme 3",
        "JBL Xtreme 4",
        "JBL Xtreme 5",
        "JBL Boombox",
        "JBL Pulse 3",
        "JBL Pulse 4",
        "JBL Pulse 5",
        "JBL Tuner 3",
        "JBL Clip 5",
        "JBL Flip 4",
        "JBL Flip 5",
        "JBL Flip 6",
        "JBL Flip 7",
        "JBL Go 4",
        "JBL Go 5",
        "JBL Grip",
    };

    public static bool Matches(string? deviceName)
    {
        if (string.IsNullOrWhiteSpace(deviceName))
        {
            return false;
        }

        foreach (var model in Models)
        {
            if (deviceName.IndexOf(model, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return true;
            }
        }

        return false;
    }
}
