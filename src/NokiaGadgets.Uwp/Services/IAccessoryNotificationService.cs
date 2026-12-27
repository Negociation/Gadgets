using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.Services
{
    public interface IAccessoryNotificationService
    {
        Task ObserveAsync(IReadOnlyList<ConnectedDevice> devices);

        Task ObserveAsync(IReadOnlyList<ConnectedDevice> devices, string source);
    }
}
