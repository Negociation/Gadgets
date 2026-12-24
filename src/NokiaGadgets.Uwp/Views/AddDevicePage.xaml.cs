using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Uwp.ViewModels;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class AddDevicePage : Page
    {
        public AddDevicePage()
        {
            ViewModel = App.Services.GetRequiredService<AddDeviceViewModel>();
            InitializeComponent();
            DataContext = ViewModel;
            HeaderTitle.Text = ViewModel.Title;
        }

        public AddDeviceViewModel ViewModel { get; }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            await ViewModel.ScanAsync();
        }

        private async void DeviceList_ItemClick(object sender, ItemClickEventArgs e)
        {
            await ViewModel.PairAsync(e.ClickedItem as UnpairedAccessoryViewModel);
        }
    }
}
