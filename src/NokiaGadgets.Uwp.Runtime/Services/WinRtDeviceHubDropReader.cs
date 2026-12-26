using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtDeviceHubDropReader
    {
        public static async Task<IReadOnlyList<DeviceHubDeviceFile>> ReadAsync()
        {
            var files = new List<DeviceHubDeviceFile>();
            try
            {
                var localFolder = await TryLocalDropFolderAsync().ConfigureAwait(false);
                if (localFolder != null)
                {
                    foreach (var file in await localFolder.GetFilesAsync())
                    {
                        AddParsed(files, file.Name, await FileIO.ReadTextAsync(file));
                    }
                }
                else
                {
                    RuntimeDiagnosticLog.Write("oem-drop", "folder missing name=" + ModernGadgetsPreference.DropFolderName);
                }

                if (files.Count == 0)
                {
                    foreach (var parsed in DeviceHubDropCopy.ReadParsed(DeviceHubServiceContract.MailboxDropFolder))
                    {
                        files.Add(parsed);
                        RuntimeDiagnosticLog.Write(
                            "oem-drop",
                            "mailbox addr=" + parsed.BluetoothAddress
                            + " connected=" + parsed.IsConnected
                            + " battery=" + (parsed.BatteryPercent.HasValue ? parsed.BatteryPercent.Value.ToString() : "null")
                            + " charging=" + parsed.IsCharging);
                    }
                }

                RuntimeDiagnosticLog.Write("oem-drop", "files=" + files.Count);
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("oem-drop", exception);
            }

            return files;
        }

        private static async Task<StorageFolder> TryLocalDropFolderAsync()
        {
            var item = await ApplicationData.Current.LocalFolder
                .TryGetItemAsync(ModernGadgetsPreference.DropFolderName);
            return item as StorageFolder;
        }

        private static void AddParsed(List<DeviceHubDeviceFile> files, string name, string payload)
        {
            var parsed = DeviceHubDeviceFile.TryParse(payload);
            if (parsed != null)
            {
                files.Add(parsed);
                RuntimeDiagnosticLog.Write(
                    "oem-drop",
                    name
                    + " addr=" + parsed.BluetoothAddress
                    + " connected=" + parsed.IsConnected
                    + " battery=" + (parsed.BatteryPercent.HasValue ? parsed.BatteryPercent.Value.ToString() : "null")
                    + " charging=" + parsed.IsCharging);
            }
            else
            {
                RuntimeDiagnosticLog.Write("oem-drop", name + " parse-failed");
            }
        }
    }
}
