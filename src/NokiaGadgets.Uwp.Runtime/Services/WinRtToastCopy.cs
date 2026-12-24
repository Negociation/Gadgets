using System;
using NokiaGadgets.Core;
using Windows.ApplicationModel.Resources;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtToastCopy
    {
        public static string Text(string key, string fallback)
        {
            try
            {
                var value = ResourceLoader.GetForViewIndependentUse().GetString(key.Replace('.', '/'));
                return string.IsNullOrWhiteSpace(value) ? fallback : value;
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtToastCopy", exception);
                return fallback;
            }
        }

        public static string Localize(string title, string body)
        {
            var key = AccessoryToastCopy.KeyFor(title, body);
            if (string.IsNullOrWhiteSpace(key))
            {
                return body;
            }

            try
            {
                var loader = ResourceLoader.GetForViewIndependentUse();
                var format = loader.GetString(key.Replace('.', '/'));
                if (string.IsNullOrWhiteSpace(format))
                {
                    return body;
                }

                return string.Format(format, AccessoryToastCopy.ArgumentsFor(title, body));
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtToastCopy", exception);
                return body;
            }
        }
    }
}
