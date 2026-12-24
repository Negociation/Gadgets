using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class PairingErrorPage : Page
    {
        private readonly INavigator _navigator;
        private PairingErrorLaunch _launch;

        public PairingErrorPage()
        {
            InitializeComponent();
            _navigator = App.Services.GetRequiredService<INavigator>();
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _launch = e.Parameter as PairingErrorLaunch
                ?? new PairingErrorLaunch(NokiaGadgets.Domain.AccessoryKind.TreasureTag, string.Empty);
            var tutorial = PairingErrorTutorial.For(_launch.Kind, _launch.DeviceName);
            HeaderTitle.Text = tutorial.DeviceName;
            ErrorImage.Source = new BitmapImage(new System.Uri(tutorial.ErrorImageUri));
            ErrorMessage.Text = tutorial.ErrorMessageHasName
                ? UiCopy.Format(tutorial.ErrorMessageKey, tutorial.DeviceName)
                : UiCopy.Get(tutorial.ErrorMessageKey);
            if (string.IsNullOrWhiteSpace(tutorial.SecondaryMessageKey))
            {
                SecondaryMessage.Visibility = Visibility.Collapsed;
            }
            else
            {
                SecondaryMessage.Visibility = Visibility.Visible;
                SecondaryMessage.Text = UiCopy.Get(tutorial.SecondaryMessageKey);
            }

            HowToResetButton.Content = tutorial.HowToResetHasName
                ? UiCopy.Format(tutorial.HowToResetKey, tutorial.DeviceName)
                : UiCopy.Get(tutorial.HowToResetKey);
            PairingContentHost.Apply(ContentScroll, CenteredHost);
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            PairingContentHost.Apply(ContentScroll, CenteredHost);
        }

        private void ContentScroll_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            PairingContentHost.Apply(ContentScroll, CenteredHost);
        }

        private void HowToResetButton_Click(object sender, RoutedEventArgs e)
        {
            _navigator.NavigateInShell(NavigationDestination.PairingReset, _launch);
        }
    }
}
