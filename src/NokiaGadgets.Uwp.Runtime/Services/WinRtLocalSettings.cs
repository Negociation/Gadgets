using System;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public sealed class WinRtLocalSettings : ILocalSettings
    {
        public bool Contains(string key)
        {
            try
            {
                return ApplicationData.Current.LocalSettings.Values.ContainsKey(key);
            }
            catch (Exception)
            {
                return false;
            }
        }

        public object? Get(string key)
        {
            try
            {
                var values = ApplicationData.Current.LocalSettings.Values;
                if (values.ContainsKey(key))
                {
                    return values[key];
                }
            }
            catch (Exception)
            {
            }

            object? fallback;
            return LocalSettingsDefaults.Values.TryGetValue(key, out fallback) ? fallback : null;
        }

        public void Set(string key, object value)
        {
            try
            {
                ApplicationData.Current.LocalSettings.Values[key] = value;
            }
            catch (Exception)
            {
            }
        }
    }
}
