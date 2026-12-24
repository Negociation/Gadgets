using System.Threading.Tasks;

namespace NokiaGadgets.Uwp.Services
{
    public interface INfcAccessoryService
    {
        Task InitializeAsync();

        Task<string?> IngestUriAsync(string uri);
    }
}
