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
            Loaded += OnLoaded;
            ApplyCompactLayout();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ApplyCompactLayout();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyCompactLayout();
        }

        private void ApplyCompactLayout()
        {
            var windowWidth = CompactOptionChrome.ResolveWindowWidth(this);
            CompactOptionChrome.ApplyToggleLabels(
                LedSwitch,
                SettingsLayout.HidesToggleLabels(windowWidth),
                UiCopy.Get(UiStringKeys.SettingsOn),
                UiCopy.Get(UiStringKeys.SettingsOff));
            CompactOptionChrome.StackControlBelowCopy(
                DescriptionText,
                LedSwitch,
                SettingsLayout.StacksControlBelowCopy(windowWidth));
        }

        public event RoutedEventHandler Toggled;

        private void LedSwitch_Toggled(object sender, RoutedEventArgs e)
        {
            Toggled?.Invoke(this, e);
        }
    }
}
