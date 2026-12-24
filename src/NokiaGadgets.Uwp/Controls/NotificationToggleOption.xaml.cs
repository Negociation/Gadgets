using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class NotificationToggleOption : UserControl
    {
        public NotificationToggleOption()
        {
            InitializeComponent();
            LedSwitch.OnContent = UiCopy.Get(UiStringKeys.SettingsOn);
            LedSwitch.OffContent = UiCopy.Get(UiStringKeys.SettingsOff);
        }

        public event RoutedEventHandler Toggled;

        private void LedSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            Toggled?.Invoke(this, e);
        }
    }
}
