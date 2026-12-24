using System.Threading.Tasks;
using NokiaGadgets.Uwp.ViewModels;

namespace NokiaGadgets.Uwp.Services
{
    public interface INotificationAppIconLoader
    {
        Task LoadAsync(ExclusionAppViewModel app);
    }
}
