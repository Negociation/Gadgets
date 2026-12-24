namespace NokiaGadgets.Core;

public sealed class TileLocationFrame
{
    public TileLocationFrame(double identityOpacity, double locationOpacity)
    {
        IdentityOpacity = identityOpacity;
        LocationOpacity = locationOpacity;
    }

    public double IdentityOpacity { get; }

    public double LocationOpacity { get; }
}
