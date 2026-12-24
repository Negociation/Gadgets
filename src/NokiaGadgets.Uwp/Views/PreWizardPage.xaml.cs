using System;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.ViewModels;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media.Animation;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class PreWizardPage : Page
    {
        public PreWizardPage()
        {
            InitializeComponent();
            ViewModel = App.Services.GetRequiredService<PreWizardViewModel>();
            DataContext = ViewModel;
        }

        public PreWizardViewModel ViewModel { get; }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            RootShellChrome.ApplyPreWizard(this);
            if (!await ViewModel.ActivateAsync(e.Parameter as string))
            {
                return;
            }

            await FadeOutAsync();
            ViewModel.LeaveForWizard();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            ViewModel.Cancel();
            base.OnNavigatedFrom(e);
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            Window.Current.SetTitleBar(TitleBarDragRegion);
            RootShellChrome.ApplyPreWizard(this);
            ApplyLandingScrollHost();
        }

        private void LandingScroll_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyLandingScrollHost();
        }

        private void ApplyLandingScrollHost()
        {
            if (LandingScroll != null && LandingHost != null)
            {
                LandingHost.MinHeight = LandingScroll.ActualHeight;
            }
        }

        private async Task FadeOutAsync()
        {
            var fade = new DoubleAnimation
            {
                From = 1,
                To = 0,
                Duration = new Duration(TimeSpan.FromMilliseconds(280))
            };
            var storyboard = new Storyboard();
            Storyboard.SetTarget(fade, LandingStack);
            Storyboard.SetTargetProperty(fade, "Opacity");
            storyboard.Children.Add(fade);
            var completed = new TaskCompletionSource<bool>();
            storyboard.Completed += (sender, args) => completed.TrySetResult(true);
            storyboard.Begin();
            await completed.Task;
        }
    }
}
