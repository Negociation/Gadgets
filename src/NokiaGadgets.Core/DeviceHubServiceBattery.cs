using System.Globalization;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

// Battery data collected by the patched service from live Windows device properties.
public static class DeviceHubServiceBattery
{
    private const string FilePrefix = "service-battery-";
    private const string HandsFreeFilePrefix = "handsfree-battery-";
    private const string FileSuffix = ".txt";

    public static IReadOnlyList<DeviceHubDeviceFile> ApplyHandsFree(
        IReadOnlyList<DeviceHubDeviceFile> devices,
        string folder)
    {
        return devices.Select(device =>
        {
            if (!device.IsConnected || device.BatteryPercent.HasValue
                || !AccessoryGattBatteryPolicy.UsesGenericBattery(
                    device.BluetoothAddress, NokiaAccessoryCatalog.Resolve(device.Name)))
            {
                return device;
            }

            var battery = ReadBattery(
                Path.Combine(folder, FileName(device.BluetoothAddress, HandsFreeFilePrefix)),
                device.BluetoothAddress);
            return battery.HasValue ? device.WithBattery(battery.Value) : device;
        }).ToList();
    }

    public static int? ReadHandsFree(ConnectedDevice device, string folder)
    {
        if (device is null || !device.IsConnected || !AccessoryGattBatteryPolicy.UsesGenericBattery(device))
        {
            return null;
        }

        return ReadBattery(
            Path.Combine(folder, FileName(device.BluetoothAddress, HandsFreeFilePrefix)),
            device.BluetoothAddress);
    }

    public static string ReadHandsFreeDiagnostics(string folder)
    {
        return ReadDiagnosticsFrom(HandsFreeFilePrefix, new[] { folder });
    }

    public static IReadOnlyList<DeviceHubDeviceFile> Apply(
        IReadOnlyList<DeviceHubDeviceFile> devices,
        params string[] folders)
    {
        return devices.Select(device =>
        {
            if (!device.IsConnected || device.BatteryPercent.HasValue)
            {
                return device;
            }

            foreach (var folder in folders)
            {
                var battery = ReadBattery(Path.Combine(folder, FileName(device.BluetoothAddress)), device.BluetoothAddress);
                if (battery.HasValue)
                {
                    return device.WithBattery(battery.Value);
                }
            }

            return device;
        }).ToList();
    }

    public static string ReadDiagnostics(params string[] folders)
    {
        return ReadDiagnosticsFrom(FilePrefix, folders);
    }

    private static string ReadDiagnosticsFrom(string prefix, string[] folders)
    {
        foreach (var folder in folders)
        {
            try
            {
                if (!Directory.Exists(folder))
                {
                    continue;
                }

                var entries = Directory.GetFiles(folder, prefix + "*" + FileSuffix)
                    .OrderBy(path => path, StringComparer.OrdinalIgnoreCase)
                    .Select(ReadText)
                    .Where(text => text != null)
                    .Select(text => text!.Trim().Replace("\r", string.Empty).Replace("\n", "; "))
                    .ToList();
                if (entries.Count > 0)
                {
                    return string.Join(" | ", entries);
                }
            }
            catch (IOException exception)
            {
                return "read failed: " + exception.Message;
            }
            catch (UnauthorizedAccessException exception)
            {
                return "access denied: " + exception.Message;
            }
        }

        return string.Empty;
    }

    private static string FileName(string address, string prefix = FilePrefix)
    {
        return prefix + address.Replace(":", string.Empty).ToUpperInvariant() + FileSuffix;
    }

    private static int? ReadBattery(string path, string address)
    {
        var text = ReadText(path);
        if (text == null)
        {
            return null;
        }

        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var line in text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = line.IndexOf('|');
            if (separator > 0)
            {
                fields[line.Substring(0, separator)] = line.Substring(separator + 1).Trim();
            }
        }

        if (!fields.TryGetValue("end", out var end) || end != "1"
            || !fields.TryGetValue("btaddress", out var storedAddress)
            || !ConnectedDevice.IsBluetoothAddress(storedAddress)
            || !string.Equals(ConnectedDevice.NormalizeAddress(storedAddress), address, StringComparison.OrdinalIgnoreCase)
            || !fields.TryGetValue("batterylevel", out var value)
            || !int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var percent)
            || percent > 100)
        {
            return null;
        }

        return percent;
    }

    private static string? ReadText(string path)
    {
        try
        {
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
            using (var reader = new StreamReader(stream))
            {
                return reader.ReadToEnd();
            }
        }
        catch (FileNotFoundException)
        {
            // Older service patches do not publish this file.
            return null;
        }
        catch (DirectoryNotFoundException)
        {
            return null;
        }
        catch (IOException)
        {
            // The service may be rewriting the file; the other location can still be read.
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }
}
