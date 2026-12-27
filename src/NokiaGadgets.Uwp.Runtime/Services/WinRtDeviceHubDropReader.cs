using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtDeviceHubDropReader
    {
        private static readonly object Gate = new object();
        private static string _lastSummary;
        private static string _lastServiceBattery;

        public static async Task<IReadOnlyList<DeviceHubDeviceFile>> ReadAsync()
        {
            try
            {
                var local = Path.Combine(
                    ApplicationData.Current.LocalFolder.Path,
                    ModernGadgetsPreference.DropFolderName);
                var files = DeviceHubDropSelection.ReadNewest(local, DeviceHubServiceContract.MailboxDropFolder);
                if (files.Count == 0)
                {
                    files = await ReadLocalStorageAsync().ConfigureAwait(false);
                }

                var localRoot = ApplicationData.Current.LocalFolder.Path;
                files = DeviceHubServiceBattery.Apply(files, localRoot, DeviceHubServiceContract.MailboxFolder);
                var handsFreeFolder = DeviceHubServiceContract.HandsFreeBatteryFolder;
                files = DeviceHubServiceBattery.ApplyHandsFree(files, handsFreeFolder);
                var diagnostics = DeviceHubServiceBattery.ReadDiagnostics(localRoot, DeviceHubServiceContract.MailboxFolder);
                var handsFreeDiagnostics = DeviceHubServiceBattery.ReadHandsFreeDiagnostics(handsFreeFolder);
                if (!string.IsNullOrEmpty(handsFreeDiagnostics))
                {
                    diagnostics = string.IsNullOrEmpty(diagnostics)
                        ? "handsfree: " + handsFreeDiagnostics
                        : diagnostics + " | handsfree: " + handsFreeDiagnostics;
                }
                LogServiceBattery(diagnostics);
                LogChanges(files);
                return files;
            }
            catch (Exception exception)
            {
                RuntimeDiagnosticLog.Write("oem-drop", exception);
                return Array.Empty<DeviceHubDeviceFile>();
            }
        }

        private static async Task<IReadOnlyList<DeviceHubDeviceFile>> ReadLocalStorageAsync()
        {
            var files = new List<DeviceHubDeviceFile>();
            var folder = await ApplicationData.Current.LocalFolder
                .TryGetItemAsync(ModernGadgetsPreference.DropFolderName) as StorageFolder;
            if (folder == null)
            {
                return files;
            }

            foreach (var file in await folder.GetFilesAsync())
            {
                var parsed = DeviceHubDeviceFile.TryParse(await FileIO.ReadTextAsync(file));
                if (parsed != null)
                {
                    files.Add(parsed);
                }
            }

            return files;
        }

        private static void LogServiceBattery(string diagnostics)
        {
            lock (Gate)
            {
                if (string.Equals(diagnostics, _lastServiceBattery, StringComparison.Ordinal))
                {
                    return;
                }

                _lastServiceBattery = diagnostics;
            }

            RuntimeDiagnosticLog.Write(
                "service-battery",
                string.IsNullOrEmpty(diagnostics) ? "no service battery data" : diagnostics);
        }

        private static void LogChanges(IReadOnlyList<DeviceHubDeviceFile> files)
        {
            var summary = string.Join("; ", files
                .OrderBy(file => file.BluetoothAddress, StringComparer.OrdinalIgnoreCase)
                .Select(file => file.BluetoothAddress
                    + " connected=" + file.IsConnected
                    + " battery=" + (file.BatteryPercent.HasValue ? file.BatteryPercent.Value.ToString() : "null")
                    + " charging=" + file.IsCharging));
            lock (Gate)
            {
                if (string.Equals(summary, _lastSummary, StringComparison.Ordinal))
                {
                    return;
                }

                _lastSummary = summary;
            }

            RuntimeDiagnosticLog.Write("oem-drop", "files=" + files.Count + " " + summary);
        }
    }
}
