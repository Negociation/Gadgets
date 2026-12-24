using System;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using Windows.Devices.Geolocation;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtLocationFixSource : ILocationFixSource
    {
        public async Task<LocationFix> GetCurrentAsync()
        {
            try
            {
                var access = await Geolocator.RequestAccessAsync();
                if (access != GeolocationAccessStatus.Allowed)
                {
                    return null;
                }

                var locator = new Geolocator
                {
                    DesiredAccuracy = PositionAccuracy.Default
                };
                locator.DesiredAccuracyInMeters = 50;
                var position = await locator.GetGeopositionAsync(
                    TimeSpan.FromMinutes(1),
                    TimeSpan.FromSeconds(12));
                if (position == null || position.Coordinate == null || position.Coordinate.Point == null)
                {
                    return null;
                }

                var point = position.Coordinate.Point.Position;
                return new LocationFix(point.Latitude, point.Longitude);
            }
            catch (Exception)
            {
                return null;
            }
        }
    }
}
