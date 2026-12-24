using NokiaGadgets.Domain;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtAppDataPaths : IAppDataPaths
    {
        public string LocalFolderPath => ApplicationData.Current.LocalFolder.Path;
    }
}
