using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class DeviceOverviewOptionCard : UserControl
    {
        public DeviceOverviewOptionCard()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            ApplyCompactLayout();
        }

        public event RoutedEventHandler ConnectClicked;

        public event RoutedEventHandler PlayClicked;

        public event RoutedEventHandler PinToggled;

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
            var stackControl = SettingsLayout.StacksControlBelowCopy(CompactOptionChrome.ResolveWindowWidth(this));
            StackControl(ConnectButton, stackControl);
            StackControl(PlayButton, stackControl);
            StackControl(PinToggle, stackControl);
        }

        private void StackControl(FrameworkElement control, bool stackControl)
        {
            CompactOptionChrome.StackControlBelowCopy(DescriptionText, control, stackControl);
            if (!stackControl)
            {
                control.Margin = new Thickness(12, 0, 0, 0);
            }
        }

        private void ConnectButton_Click(object sender, RoutedEventArgs e)
        {
            ConnectClicked?.Invoke(this, e);
        }

        private void PlayButton_Click(object sender, RoutedEventArgs e)
        {
            PlayClicked?.Invoke(this, e);
        }

        private void PinToggle_Toggled(object sender, RoutedEventArgs e)
        {
            PinToggled?.Invoke(PinToggle, e);
        }
    }
}
