using System.Threading.Tasks;
using NokiaGadgets.Core;

namespace NokiaGadgets.Uwp.Services
{
    public interface IBluetoothPairingService
    {
        Task<bool> PairAsync(UnpairedAccessory accessory);
    }
}
