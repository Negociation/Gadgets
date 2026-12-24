using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Services;
using NokiaGadgets.Uwp.ViewModels;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class AboutPage : Page
    {
        public AboutPage()
        {
            ViewModel = App.Services.GetRequiredService<SettingsViewModel>();
            InitializeComponent();
            DataContext = ViewModel;
        }

        public SettingsViewModel ViewModel { get; }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            ApplyAboutLayout();
            ViewModel.Activate();
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyAboutLayout();
        }

        private void ApplyAboutLayout()
        {
            var windowWidth = Window.Current == null ? ActualWidth : Window.Current.Bounds.Width;
            var pagePadding = ContentLayout.ResolvePageHorizontalPadding(windowWidth);
            var screenPadding = ContentLayout.ResolveScreenHorizontalPadding(windowWidth);
            AboutRoot.Padding = new Thickness(pagePadding, 16, pagePadding, 24);
            ContentColumn.Padding = new Thickness(screenPadding, 0, screenPadding, 0);
            CenteredContent.Apply(this, ContentColumn, ContentLayout.ResolveCenteredContentPadding(windowWidth));
        }
    }
}
