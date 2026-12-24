using System;
using System.IO;
using NokiaGadgets.Core;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Services
{
    public static class NavigationStateStore
    {
        private const string FileName = "navigation-state.txt";

        public static void Save(string route, string address)
        {
            try
            {
                File.WriteAllText(
                    FilePath(),
                    (route ?? string.Empty) + Environment.NewLine + (address ?? string.Empty));
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("NavigationStateStore.Save", exception);
            }
        }

        public static bool TryLoad(out string route, out string address)
        {
            route = string.Empty;
            address = string.Empty;
            try
            {
                var path = FilePath();
                if (!File.Exists(path))
                {
                    return false;
                }

                var lines = File.ReadAllLines(path);
                if (lines.Length == 0 || string.IsNullOrWhiteSpace(lines[0]))
                {
                    return false;
                }

                route = lines[0].Trim();
                address = lines.Length > 1 ? lines[1].Trim() : string.Empty;
                return true;
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("NavigationStateStore.TryLoad", exception);
                return false;
            }
        }

        public static void Clear()
        {
            try
            {
                var path = FilePath();
                if (File.Exists(path))
                {
                    File.Delete(path);
                }
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("NavigationStateStore.Clear", exception);
            }
        }

        public static string LaunchArguments(string route, string address)
        {
            if (string.Equals(route, NavigationRouteNames.Device, StringComparison.OrdinalIgnoreCase)
                && !string.IsNullOrWhiteSpace(address))
            {
                return AccessoryToastFactory.LaunchArguments(address);
            }

            return string.Empty;
        }

        private static string FilePath()
        {
            return Path.Combine(ApplicationData.Current.LocalFolder.Path, FileName);
        }
    }
}
