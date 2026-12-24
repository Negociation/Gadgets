namespace NokiaGadgets.Core;

public sealed class LocationFix
{
    public LocationFix(double latitude, double longitude)
    {
        Latitude = latitude;
        Longitude = longitude;
    }

    public double Latitude { get; }

    public double Longitude { get; }
}
