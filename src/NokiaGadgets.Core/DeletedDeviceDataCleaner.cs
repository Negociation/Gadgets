using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class DeletedDeviceDataCleaner
{
    public const string BatteryCacheFileName = "accessory-battery-cache.txt";
    private const string PendingSettingsFileName = "deleted-device-settings-pending.txt";
    private const string NavigationStateFileName = "navigation-state.txt";

    private readonly string _folder;
    private readonly Func<IDictionary<string, object>?> _settings;

    public DeletedDeviceDataCleaner(string folder, Func<IDictionary<string, object>?> settings)
    {
        _folder = folder ?? throw new ArgumentNullException(nameof(folder));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
    }

    public void Clear(string bluetoothAddress)
    {
        var address = ConnectedDevice.NormalizeAddress(bluetoothAddress);
        var prefix = DeviceNotificationSettingsKey.For(address, string.Empty);

        RemoveNotificationSettings(prefix);
        RemoveMappedEntries(LocalSettingsConstants.QuietZonesFileName, address);
        RemoveMappedEntries(LocalSettingsConstants.NotificationInclusionsFileName, address);
        RemoveFromSet(LocalSettingsConstants.BluetoothDisconnectHoldFileName, address);
        RemoveFromSet(LocalSettingsConstants.BluetoothManualDisconnectFileName, address);
        DeleteIcons("TreasureTagIcons", address);
        DeleteIcons("TreasureTagTiles", address);
        ClearNavigation(address);
        new AccessoryBatteryCache(Path.Combine(_folder, BatteryCacheFileName)).Forget(address);
        FileTreasureTagAlertDeduplicator.Forget(_folder, address);

        var settings = _settings();
        if (settings == null)
        {
            var pendingPath = Path.Combine(_folder, PendingSettingsFileName);
            var pending = File.Exists(pendingPath)
                ? File.ReadAllLines(pendingPath).ToList()
                : new List<string>();
            if (!pending.Contains(address, StringComparer.OrdinalIgnoreCase))
            {
                pending.Add(address);
                File.WriteAllLines(pendingPath, pending);
            }

            return;
        }

        ClearSettings(settings, address);
    }

    public void ClearPendingSettings()
    {
        var path = Path.Combine(_folder, PendingSettingsFileName);
        if (!File.Exists(path))
        {
            return;
        }

        var settings = _settings();
        if (settings == null)
        {
            return;
        }

        foreach (var address in File.ReadAllLines(path).Where(line => !string.IsNullOrWhiteSpace(line)))
        {
            ClearSettings(settings, address);
        }

        File.Delete(path);
    }

    private static void ClearSettings(IDictionary<string, object> settings, string address)
    {
        var prefix = DeviceNotificationSettingsKey.For(address, string.Empty);
        foreach (var key in settings.Keys.ToList())
        {
            if (key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            {
                settings.Remove(key);
            }
        }

        if (settings.TryGetValue(AccessoryMonitorSchedule.SnapshotSettingsKey, out var raw) && raw != null)
        {
            var state = AccessoryMonitorStateCodec.Decode(raw.ToString());
            var remaining = state.Devices
                .Where(pair => !string.Equals(pair.Key, address, StringComparison.OrdinalIgnoreCase))
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.OrdinalIgnoreCase);
            if (remaining.Count != state.Devices.Count)
            {
                settings[AccessoryMonitorSchedule.SnapshotSettingsKey] =
                    AccessoryMonitorStateCodec.Encode(new AccessoryMonitorState(state.HasBaseline, remaining));
            }
        }
    }

    private void RemoveNotificationSettings(string prefix)
    {
        var path = Path.Combine(_folder, LocalSettingsConstants.NotificationSettingsFileName);
        if (!File.Exists(path))
        {
            return;
        }

        var values = DeviceNotificationSettingsCodec.Decode(File.ReadAllText(path));
        var remaining = values
            .Where(pair => !pair.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        if (remaining.Count != values.Count)
        {
            File.WriteAllText(path, DeviceNotificationSettingsCodec.Encode(remaining));
        }
    }

    private void RemoveMappedEntries(string fileName, string address)
    {
        var path = Path.Combine(_folder, fileName);
        if (!File.Exists(path))
        {
            return;
        }

        // Preserve the original lines because notification inclusions share this format.
        var lines = File.ReadAllLines(path);
        var remaining = lines.Where(line =>
        {
            var separator = line.IndexOf('\t');
            var key = (separator < 0 ? line : line.Substring(0, separator)).Trim();
            return !string.Equals(key, address, StringComparison.OrdinalIgnoreCase);
        }).ToArray();
        if (remaining.Length != lines.Length)
        {
            File.WriteAllLines(path, remaining);
        }
    }

    private void RemoveFromSet(string fileName, string address)
    {
        if (BluetoothAddressSetStore.Contains(_folder, fileName, address))
        {
            BluetoothAddressSetStore.Remove(_folder, fileName, address);
        }
    }

    private void DeleteIcons(string folderName, string address)
    {
        var folder = Path.Combine(_folder, folderName);
        if (!Directory.Exists(folder))
        {
            return;
        }

        foreach (var file in Directory.GetFiles(folder))
        {
            if (TreasureTagComposedIcon.IsCustomIconFile(Path.GetFileName(file), address))
            {
                File.Delete(file);
            }
        }
    }

    private void ClearNavigation(string address)
    {
        var path = Path.Combine(_folder, NavigationStateFileName);
        if (!File.Exists(path))
        {
            return;
        }

        var lines = File.ReadAllLines(path);
        if (lines.Length > 1 && string.Equals(lines[1].Trim(), address, StringComparison.OrdinalIgnoreCase))
        {
            File.Delete(path);
        }
    }
}
