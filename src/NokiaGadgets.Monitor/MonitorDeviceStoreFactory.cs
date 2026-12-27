using NokiaGadgets.Core;
using NokiaGadgets.Persistence;
using Windows.Storage;

namespace NokiaGadgets.Monitor;

internal static class MonitorDeviceStoreFactory
{
    public static SqliteDeviceStore Create()
    {
        var folder = ApplicationData.Current.LocalFolder.Path;
        var cleaner = new DeletedDeviceDataCleaner(folder, () =>
        {
            try
            {
                return (IDictionary<string, object>)ApplicationData.Current.LocalSettings.Values;
            }
            catch (Exception exception)
            {
                Program.WriteError(exception);
                return null;
            }
        });
        return new SqliteDeviceStore(Path.Combine(folder, "nokia-gadgets.db"), cleaner.Clear);
    }
}
