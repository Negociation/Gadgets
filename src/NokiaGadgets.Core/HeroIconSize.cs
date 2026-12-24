namespace NokiaGadgets.Core;

public readonly struct HeroIconSize
{
    public HeroIconSize(double width, double height)
    {
        Width = width;
        Height = height;
    }

    public double Width { get; }

    public double Height { get; }
}
