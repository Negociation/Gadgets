namespace NokiaGadgets.Core;

public static class DeviceHubDropSelection
{
    public static IReadOnlyList<DeviceHubDeviceFile> ReadNewest(params string[] folders)
    {
        var selected = new Dictionary<string, Candidate>(StringComparer.OrdinalIgnoreCase);
        foreach (var folder in folders ?? Array.Empty<string>())
        {
            if (string.IsNullOrWhiteSpace(folder))
            {
                continue;
            }

            string[] files;
            try
            {
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                files = Directory.GetFiles(folder);
            }
            catch (IOException)
            {
                continue;
            }
            catch (UnauthorizedAccessException)
            {
                continue;
            }

            foreach (var file in files)
            {
                try
                {
                    string payload;
                    using (var stream = new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                    using (var reader = new StreamReader(stream))
                    {
                        payload = reader.ReadToEnd();
                    }

                    var parsed = DeviceHubDeviceFile.TryParse(payload);
                    if (parsed is null)
                    {
                        continue;
                    }

                    var modified = File.GetLastWriteTimeUtc(file);
                    if (!selected.TryGetValue(parsed.BluetoothAddress, out var previous)
                        || modified > previous.Modified)
                    {
                        selected[parsed.BluetoothAddress] = new Candidate(parsed, modified);
                    }
                }
                catch (IOException)
                {
                    // The service may be replacing this copy; the other folder remains available.
                }
                catch (UnauthorizedAccessException)
                {
                    // The other folder may still be readable by the app.
                }
            }
        }

        return selected.Values.Select(candidate => candidate.Device).ToList();
    }

    private sealed class Candidate
    {
        public Candidate(DeviceHubDeviceFile device, DateTime modified)
        {
            Device = device;
            Modified = modified;
        }

        public DeviceHubDeviceFile Device { get; }
        public DateTime Modified { get; }
    }
}
