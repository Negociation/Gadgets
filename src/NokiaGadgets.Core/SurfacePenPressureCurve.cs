namespace NokiaGadgets.Core;

public static class SurfacePenPressureCurve
{
    public const int Minimum = 1;
    public const int DefaultLevel = 6;
    public const int Maximum = 12;
    public const int MaxGraphWidth = 800;
    public const string OptionId = "pen-pressure";
    public const string AdvancedGlyph = "\uE9D2";

    public static int Clamp(int level)
    {
        if (level < Minimum)
        {
            return Minimum;
        }

        if (level > Maximum)
        {
            return Maximum;
        }

        return level;
    }

    public static string UriFor(int level)
    {
        return "ms-appx:///Assets/Devices/PenPressure/PressureCurve" + Clamp(level) + ".png";
    }
}
