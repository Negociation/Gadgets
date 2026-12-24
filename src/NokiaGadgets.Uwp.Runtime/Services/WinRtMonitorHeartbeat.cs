using System;
using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtMonitorHeartbeat
    {
        public static bool IsAlive()
        {
            try
            {
                var path = Path.Combine(ApplicationData.Current.LocalFolder.Path, MonitorHeartbeat.FileName);
                if (!File.Exists(path))
                {
                    return false;
                }

                DateTime stamp;
                if (!DateTime.TryParse(File.ReadAllText(path).Trim(), null, System.Globalization.DateTimeStyles.RoundtripKind, out stamp))
                {
                    return false;
                }

                return MonitorHeartbeat.IsAlive(stamp.ToUniversalTime(), DateTime.UtcNow);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtMonitorHeartbeat", exception);
                return false;
            }
        }
    }
}
