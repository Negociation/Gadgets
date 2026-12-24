using NokiaGadgets.Core;
using NokiaGadgets.Uwp.ViewModels;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed class DeviceOverviewTemplateSelector : DataTemplateSelector
    {
        public DataTemplate OptionTemplate { get; set; }

        public DataTemplate ChargingTemplate { get; set; }

        public DataTemplate SettingsLaunchTemplate { get; set; }

        public DataTemplate CategoryTemplate { get; set; }

        public DataTemplate NotificationChoiceTemplate { get; set; }

        public DataTemplate NotificationToggleTemplate { get; set; }

        public DataTemplate NotificationNavigateTemplate { get; set; }

        public DataTemplate RelatedSupportTemplate { get; set; }

        protected override DataTemplate SelectTemplateCore(object item)
        {
            return Select(item);
        }

        protected override DataTemplate SelectTemplateCore(object item, DependencyObject container)
        {
            return Select(item);
        }

        private DataTemplate Select(object item)
        {
            if (item is ChargingSectionViewModel)
            {
                return ChargingTemplate;
            }

            if (item is SettingsLaunchSectionViewModel)
            {
                return SettingsLaunchTemplate;
            }

            if (item is CategoryHeaderViewModel)
            {
                return CategoryTemplate;
            }

            if (item is RelatedSupportSectionViewModel)
            {
                return RelatedSupportTemplate;
            }

            var notification = item as DeviceNotificationOptionViewModel;
            if (notification != null)
            {
                if (notification.ControlKind == DeviceNotificationControlKind.Toggle)
                {
                    return NotificationToggleTemplate;
                }

                if (notification.ControlKind == DeviceNotificationControlKind.Navigate)
                {
                    return NotificationNavigateTemplate;
                }

                return NotificationChoiceTemplate;
            }

            return OptionTemplate;
        }
    }
}
