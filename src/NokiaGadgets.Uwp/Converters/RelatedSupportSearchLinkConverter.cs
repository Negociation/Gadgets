using System;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using Windows.UI.Xaml.Data;

namespace NokiaGadgets.Uwp.Converters
{
    public sealed class RelatedSupportSearchLinkConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, string language)
        {
            var titleKey = value as string;
            if (string.IsNullOrWhiteSpace(titleKey))
            {
                titleKey = parameter as string;
            }

            var market = ResolveLanguage(parameter as string, language);
            var title = LocalizedStrings.Get(titleKey);
            var query = RelatedSupportSearchLink.ComposeQuery(title, LocalizedStrings.Get(DeviceRelatedSupportCatalog.SearchSuffixKey));
            return RelatedSupportSearchLink.Create(query, market);
        }

        public object ConvertBack(object value, Type targetType, object parameter, string language)
        {
            throw new NotSupportedException();
        }

        private static string ResolveLanguage(string parameterLanguage, string converterLanguage)
        {
            if (LooksLikeLanguage(parameterLanguage))
            {
                return parameterLanguage.Trim();
            }

            var osLanguage = LocalizedStrings.CurrentLanguage;
            if (!string.IsNullOrWhiteSpace(osLanguage))
            {
                return osLanguage;
            }

            if (LooksLikeLanguage(converterLanguage))
            {
                return converterLanguage.Trim();
            }

            return RelatedSupportSearchLink.DefaultMarket;
        }

        private static bool LooksLikeLanguage(string value)
        {
            return !string.IsNullOrWhiteSpace(value) && value.IndexOf('-') > 0;
        }
    }
}
