using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Uwp.Services
{
    public interface ILiveTilesService
    {
        void Initialize();

        Task RefreshAsync(IReadOnlyList<ConnectedDevice> devices, IReadOnlyList<string> pinnedAddresses);

        Task<bool> PinAsync(ConnectedDevice device);

        Task UnpinAsync(string bluetoothAddress);
    }
}
