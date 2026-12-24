using System;
using Windows.ApplicationModel.Resources;
using Windows.Globalization;

namespace NokiaGadgets.Uwp.Helpers
{
    public static class LocalizedStrings
    {
        private static ResourceLoader _loader;

        private static ResourceLoader Loader
        {
            get
            {
                if (_loader == null)
                {
                    try
                    {
                        _loader = ResourceLoader.GetForCurrentView();
                    }
                    catch (Exception)
                    {
                        _loader = ResourceLoader.GetForViewIndependentUse();
                    }
                }

                return _loader;
            }
        }

        public static string CurrentLanguage
        {
            get
            {
                try
                {
                    var overrideLanguage = ApplicationLanguages.PrimaryLanguageOverride;
                    if (!string.IsNullOrWhiteSpace(overrideLanguage))
                    {
                        return overrideLanguage;
                    }

                    var languages = ApplicationLanguages.Languages;
                    if (languages != null && languages.Count > 0 && !string.IsNullOrWhiteSpace(languages[0]))
                    {
                        return languages[0];
                    }
                }
                catch (Exception)
                {
                }

                return "pt-BR";
            }
        }

        public static void Reset()
        {
            _loader = null;
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            try
            {
                var value = Loader.GetString(key.Replace('.', '/'));
                return string.IsNullOrEmpty(value) ? key : value;
            }
            catch (Exception)
            {
                return key;
            }
        }
    }
}
