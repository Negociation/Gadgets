using System.IO;
using NokiaGadgets.Core;
using Windows.Globalization;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtAppLanguageSettings
    {
        public static string Read()
        {
            try
            {
                var path = FilePath();
                if (File.Exists(path))
                {
                    return AppLanguageCatalog.Normalize(File.ReadAllText(path).Trim());
                }
            }
            catch (System.Exception)
            {
            }

            var values = ApplicationData.Current.LocalSettings.Values;
            if (values.ContainsKey(LocalSettingsConstants.AppLanguageOverride))
            {
                return AppLanguageCatalog.Normalize(values[LocalSettingsConstants.AppLanguageOverride] as string);
            }

            return string.Empty;
        }

        public static void Save(string tag)
        {
            var normalized = AppLanguageCatalog.Normalize(tag);
            ApplicationData.Current.LocalSettings.Values[LocalSettingsConstants.AppLanguageOverride] = normalized;
            try
            {
                File.WriteAllText(FilePath(), normalized);
            }
            catch (System.Exception)
            {
            }
        }

        public static void ApplySavedOverride()
        {
            try
            {
                ApplicationLanguages.PrimaryLanguageOverride = Read();
            }
            catch (System.Exception)
            {
            }
        }

        private static string FilePath()
        {
            return Path.Combine(ApplicationData.Current.LocalFolder.Path, LocalSettingsConstants.AppLanguageFileName);
        }
    }
}
