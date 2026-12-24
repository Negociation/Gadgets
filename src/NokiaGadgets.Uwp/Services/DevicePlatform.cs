using System;
using Windows.System.Profile;

namespace NokiaGadgets.Uwp.Services
{
    public static class DevicePlatform
    {
        public static bool IsDesktop
        {
            get
            {
                try
                {
                    return string.Equals(
                        AnalyticsInfo.VersionInfo.DeviceFamily,
                        "Windows.Desktop",
                        StringComparison.OrdinalIgnoreCase);
                }
                catch (Exception)
                {
                    return true;
                }
            }
        }
    }
}
