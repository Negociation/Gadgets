using System.Threading.Tasks;
using NokiaGadgets.Uwp.ViewModels;

namespace NokiaGadgets.Uwp.Services
{
    public interface IDialogService
    {
        Task ShowMessageAsync(string title, string content, string closeButtonText);

        Task ShowExclusionDetailsAsync(ExclusionAppViewModel app);

        Task ShowDeviceDetailsAsync(DeviceListingDetailsViewModel details);

        Task<bool> ConfirmBluetoothOffAsync();
    }
}
