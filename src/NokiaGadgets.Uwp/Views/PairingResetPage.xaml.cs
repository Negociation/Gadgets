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
    public sealed partial class PairingResetPage : Page
    {
        private readonly INavigator _navigator;

        public PairingResetPage()
        {
            InitializeComponent();
            _navigator = App.Services.GetRequiredService<INavigator>();
            OkButton.Content = UiCopy.Get(UiStringKeys.PairingErrorOk);
        }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            var launch = e.Parameter as PairingErrorLaunch
                ?? new PairingErrorLaunch(NokiaGadgets.Domain.AccessoryKind.TreasureTag, string.Empty);
            var tutorial = PairingErrorTutorial.For(launch.Kind, launch.DeviceName);
            HeaderTitle.Text = tutorial.HowToResetHasName
                ? UiCopy.Format(tutorial.ResetTitleKey, tutorial.DeviceName)
                : UiCopy.Get(tutorial.ResetTitleKey);

            StepsPanel.Children.Clear();
            foreach (var step in tutorial.ResetSteps)
            {
                if (!string.IsNullOrWhiteSpace(step.ImageUri))
                {
                    StepsPanel.Children.Add(new Image
                    {
                        Source = new BitmapImage(new System.Uri(step.ImageUri)),
                        MaxWidth = 280,
                        MaxHeight = 200,
                        Stretch = Windows.UI.Xaml.Media.Stretch.Uniform,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        Margin = new Thickness(0, 8, 0, 8)
                    });
                }

                StepsPanel.Children.Add(new TextBlock
                {
                    Text = UiCopy.Get(step.TextKey),
                    FontSize = 16,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(0, 0, 0, 12)
                });
            }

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

        private void OkButton_Click(object sender, RoutedEventArgs e)
        {
            _navigator.GoBackInShell();
        }
    }
}
