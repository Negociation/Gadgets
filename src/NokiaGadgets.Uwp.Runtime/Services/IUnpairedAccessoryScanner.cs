using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;

namespace NokiaGadgets.Uwp.Services
{
    public interface IUnpairedAccessoryScanner
    {
        Task<IReadOnlyList<UnpairedAccessory>> FindNearbyAsync();
    }
}
