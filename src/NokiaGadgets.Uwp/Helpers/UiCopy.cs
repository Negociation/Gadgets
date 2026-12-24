using System;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class UiCopy
    {
        public static string Get(string key)
        {
            var value = LocalizedStrings.Get(key);
            return string.IsNullOrWhiteSpace(value) ? key : value;
        }

        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args ?? Array.Empty<object>());
        }
    }
}
