using System;
using System.Collections.Generic;
using System.IO;
using NokiaGadgets.Core;
using NokiaGadgets.Persistence;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtDeviceStoreFactory
    {
        public static SqliteDeviceStore Create(string localFolder = null)
        {
            var folder = localFolder ?? ApplicationData.Current.LocalFolder.Path;
            var cleaner = CreateCleaner(folder);
            return new SqliteDeviceStore(Path.Combine(folder, "nokia-gadgets.db"), address =>
            {
                try
                {
                    WinRtTreasureTagBackground.UnregisterDevice(address);
                }
                finally
                {
                    cleaner.Clear(address);
                }
            });
        }

        public static void ClearPendingSettings()
        {
            CreateCleaner(ApplicationData.Current.LocalFolder.Path).ClearPendingSettings();
        }

        private static DeletedDeviceDataCleaner CreateCleaner(string folder)
        {
            return new DeletedDeviceDataCleaner(folder, () =>
            {
                try
                {
                    return (IDictionary<string, object>)ApplicationData.Current.LocalSettings.Values;
                }
                catch (Exception exception)
                {
                    RuntimeDiagnosticLog.Write("device-delete", exception);
                    return null;
                }
            });
        }
    }
}
