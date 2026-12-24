using System;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.ApplicationModel.Core;
using Windows.Globalization;
using Windows.UI.Xaml;

namespace NokiaGadgets.Uwp.Services
{
    public static class LanguageChangeService
    {
        public static async Task ApplyAsync(string nextTag, INotificationService notifications)
        {
            var previous = WinRtAppLanguageSettings.Read();
            var next = AppLanguageCatalog.Normalize(nextTag);
            var action = LanguageChangePolicy.Resolve(DevicePlatform.IsDesktop, previous, next);
            if (action == LanguageApplyAction.None)
            {
                return;
            }

            WinRtAppLanguageSettings.Save(next);
            try
            {
                ApplicationLanguages.PrimaryLanguageOverride = next;
                LocalizedStrings.Reset();
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("LanguageChangeService.Override", exception);
            }

            if (action == LanguageApplyAction.ShowRestartToast)
            {
                notifications?.ShowToast(
                    Text("Settings_LanguageRestartTitle", "Reinicie o aplicativo"),
                    Text("Settings_LanguageRestartBody", "Feche e abra o Nokia Gadgets para aplicar o novo idioma."),
                    null,
                    string.Empty);
                return;
            }

            try
            {
                await CoreApplication.RequestRestartAsync(string.Empty);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("LanguageChangeService.Restart", exception);
            }

            try
            {
                Application.Current.Exit();
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("LanguageChangeService.Exit", exception);
            }
        }

        private static string Text(string key, string fallback)
        {
            var value = LocalizedStrings.Get(key);
            return string.IsNullOrWhiteSpace(value) || value == key ? fallback : value;
        }
    }
}
