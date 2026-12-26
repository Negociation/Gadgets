using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.ViewModels;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class NotificationChoiceOption : UserControl
    {
        private bool _syncingChoice;

        public NotificationChoiceOption()
        {
            InitializeComponent();
            Loaded += OnLoaded;
            DataContextChanged += OnDataContextChanged;
            ApplyCompactLayout();
        }

        public event SelectionChangedEventHandler ChoiceChanged;

        public string SelectedChoice
        {
            get { return ChoiceBox.SelectedItem as string; }
        }

        public bool MatchesBoundChoice()
        {
            var option = DataContext as DeviceNotificationOptionViewModel;
            if (option == null)
            {
                return false;
            }

            return string.Equals(SelectedChoice, option.ChoiceValue, System.StringComparison.Ordinal);
        }

        public void ApplyBoundChoice()
        {
            var option = DataContext as DeviceNotificationOptionViewModel;
            if (option == null)
            {
                return;
            }

            _syncingChoice = true;
            if (!string.IsNullOrWhiteSpace(option.ChoiceValue) && ChoiceBox.Items.Contains(option.ChoiceValue))
            {
                ChoiceBox.SelectedItem = option.ChoiceValue;
            }

            var ignored = Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Low, () =>
            {
                _syncingChoice = false;
            });
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            ApplyBoundChoice();
            ApplyCompactLayout();
        }

        private void OnSizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyCompactLayout();
        }

        private void ApplyCompactLayout()
        {
            CompactOptionChrome.StackChoiceBelowCopy(
                DescriptionText,
                ChoiceBox,
                SettingsLayout.StacksChoiceBelowCopy(CompactOptionChrome.ResolveWindowWidth(this)));
        }

        private void OnDataContextChanged(FrameworkElement sender, DataContextChangedEventArgs args)
        {
            ApplyBoundChoice();
        }

        private void ChoiceBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            if (_syncingChoice)
            {
                return;
            }

            var option = DataContext as DeviceNotificationOptionViewModel;
            var bound = option == null ? null : option.ChoiceValue;
            if (string.Equals(SelectedChoice, bound, System.StringComparison.Ordinal))
            {
                return;
            }

            ChoiceChanged?.Invoke(this, e);
        }
    }
}
