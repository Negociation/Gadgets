namespace NokiaGadgets.Core;

public static class DeviceHubDropCopy
{
    public static int CopyIfModern(string oemDevicesFolder, string dropFolder, bool modernEnabled)
    {
        if (!modernEnabled)
        {
            return 0;
        }

        if (string.IsNullOrWhiteSpace(oemDevicesFolder) || !Directory.Exists(oemDevicesFolder))
        {
            return 0;
        }

        Directory.CreateDirectory(dropFolder);
        var copied = 0;
        foreach (var source in Directory.GetFiles(oemDevicesFolder))
        {
            var payload = File.ReadAllText(source);
            if (DeviceHubDeviceFile.TryParse(payload) is null)
            {
                continue;
            }

            File.WriteAllText(Path.Combine(dropFolder, Path.GetFileName(source)), payload);
            copied++;
        }

        return copied;
    }

    public static IReadOnlyList<DeviceHubDeviceFile> ReadParsed(params string[] folders)
    {
        var files = new List<DeviceHubDeviceFile>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (folders == null)
        {
            return files;
        }

        foreach (var folder in folders)
        {
            if (string.IsNullOrWhiteSpace(folder) || !Directory.Exists(folder))
            {
                continue;
            }

            foreach (var source in Directory.GetFiles(folder))
            {
                DeviceHubDeviceFile? parsed;
                try
                {
                    parsed = DeviceHubDeviceFile.TryParse(File.ReadAllText(source));
                }
                catch (IOException)
                {
                    continue;
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }

                if (parsed == null || !seen.Add(parsed.BluetoothAddress))
                {
                    continue;
                }

                files.Add(parsed);
            }
        }

        return files;
    }
}
