namespace NokiaGadgets.Core;

public sealed class MockLocationFixSource : ILocationFixSource
{
    public const double Latitude = -23.5614;

    public const double Longitude = -46.6559;

    public Task<LocationFix?> GetCurrentAsync()
    {
        return Task.FromResult<LocationFix?>(new LocationFix(Latitude, Longitude));
    }
}
