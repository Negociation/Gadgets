using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class LabeledToggleSwitch : UserControl
    {
        public static readonly DependencyProperty IsOnProperty = DependencyProperty.Register(
            nameof(IsOn),
            typeof(bool),
            typeof(LabeledToggleSwitch),
            new PropertyMetadata(false, OnIsOnChanged));

        private bool _suppressSwitchEvents;

        public LabeledToggleSwitch()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            UpdateLabel();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            UpdateLabel();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            UpdateLabel();
        }

        public event RoutedEventHandler Toggled;

        public bool IsOn
        {
            get { return (bool)GetValue(IsOnProperty); }
            set { SetValue(IsOnProperty, value); }
        }

        private static void OnIsOnChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var control = sender as LabeledToggleSwitch;
            if (control == null)
            {
                return;
            }

            control._suppressSwitchEvents = true;
            control.Switch.IsOn = control.IsOn;
            control._suppressSwitchEvents = false;
            control.UpdateLabel();
        }

        private void Switch_Toggled(object sender, RoutedEventArgs e)
        {
            if (_suppressSwitchEvents)
            {
                return;
            }

            IsOn = Switch.IsOn;
            UpdateLabel();
            Toggled?.Invoke(this, e);
        }

        private void UpdateLabel()
        {
            var hideToggleLabels = SettingsLayout.HidesToggleLabels(CompactOptionChrome.ResolveWindowWidth(this));
            StateLabel.Visibility = hideToggleLabels ? Visibility.Collapsed : Visibility.Visible;
            StateLabel.Text = Switch.IsOn
                ? UiCopy.Get(UiStringKeys.PinPinned)
                : UiCopy.Get(UiStringKeys.PinUnpinned);
        }
    }
}
