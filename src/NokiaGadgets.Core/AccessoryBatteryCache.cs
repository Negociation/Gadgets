using System.Globalization;
using System.Text;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class AccessoryBatteryCache
{
    private static readonly TimeSpan SuccessLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan FailureLifetime = TimeSpan.FromMinutes(1);
    private const int FieldCount = 5;

    private readonly string? _path;
    private readonly FileAccessoryNotificationLock? _lock;
    private readonly Func<DateTime> _utcNow;
    private Dictionary<string, Entry> _memory = NewDictionary();

    public AccessoryBatteryCache(string? path = null, Func<DateTime>? utcNow = null)
    {
        _path = path;
        _lock = path == null ? null : new FileAccessoryNotificationLock(path + ".lock");
        _utcNow = utcNow ?? (() => DateTime.UtcNow);
    }

    public bool TryGet(string address, out SharedGattBatterySnapshot snapshot)
    {
        var key = ConnectedDevice.NormalizeAddress(address);
        var found = Access(entries =>
        {
            if (entries.TryGetValue(key, out var entry) && IsFresh(entry))
            {
                return entry.Snapshot;
            }

            return null;
        }, write: false);
        snapshot = found ?? SharedGattBatterySnapshot.Empty;
        return found != null;
    }

    public void Store(string address, SharedGattBatterySnapshot snapshot)
    {
        var key = ConnectedDevice.NormalizeAddress(address);
        Access(entries =>
        {
            entries.TryGetValue(key, out var previous);
            entries[key] = new Entry(snapshot, _utcNow(), previous?.HasAttemptedHandsFree ?? false);
            return true;
        }, write: true);
    }

    public bool TryBeginHandsFree(string address)
    {
        var key = ConnectedDevice.NormalizeAddress(address);
        return Access(entries =>
        {
            entries.TryGetValue(key, out var previous);
            if (previous?.HasAttemptedHandsFree == true)
            {
                return false;
            }

            entries[key] = new Entry(
                previous?.Snapshot ?? SharedGattBatterySnapshot.Empty,
                previous?.StoredAtUtc ?? DateTime.MinValue,
                true);
            return true;
        }, write: true);
    }

    public void Forget(string address)
    {
        var key = ConnectedDevice.NormalizeAddress(address);
        var exists = Access(entries => entries.ContainsKey(key), write: false);
        if (exists)
        {
            Access(entries => entries.Remove(key), write: true);
        }
    }

    public void Observe(IEnumerable<ConnectedDevice> devices)
    {
        var disconnected = new HashSet<string>(
            devices.Where(device => !device.IsConnected).Select(device => device.BluetoothAddress),
            StringComparer.OrdinalIgnoreCase);
        if (disconnected.Count == 0)
        {
            return;
        }

        var exists = Access(entries => entries.Keys.Any(disconnected.Contains), write: false);
        if (!exists)
        {
            return;
        }

        Access(entries =>
        {
            foreach (var address in disconnected)
            {
                entries.Remove(address);
            }

            return true;
        }, write: true);
    }

    private bool IsFresh(Entry entry)
    {
        var lifetime = entry.Snapshot.Percent.HasValue ? SuccessLifetime : FailureLifetime;
        var age = _utcNow() - entry.StoredAtUtc;
        return age >= TimeSpan.Zero && age < lifetime;
    }

    private T Access<T>(Func<Dictionary<string, Entry>, T> action, bool write)
    {
        if (_path == null)
        {
            lock (_memory)
            {
                return action(_memory);
            }
        }

        using (_lock!.Acquire())
        {
            var entries = Load();
            var result = action(entries);
            if (write)
            {
                Save(entries);
            }

            return result;
        }
    }

    private Dictionary<string, Entry> Load()
    {
        var entries = NewDictionary();
        if (!File.Exists(_path))
        {
            return entries;
        }

        foreach (var line in File.ReadAllLines(_path!))
        {
            var parts = line.Split('|');
            if (parts.Length != FieldCount
                || !long.TryParse(parts[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks)
                || ticks < DateTime.MinValue.Ticks || ticks > DateTime.MaxValue.Ticks)
            {
                continue;
            }

            int? percent = int.TryParse(parts[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
                ? value
                : null;
            entries[parts[0]] = new Entry(
                new SharedGattBatterySnapshot(percent, parts[2] == "1"),
                new DateTime(ticks, DateTimeKind.Utc),
                parts[4] == "1");
        }

        return entries;
    }

    private void Save(Dictionary<string, Entry> entries)
    {
        var text = new StringBuilder();
        foreach (var pair in entries)
        {
            var entry = pair.Value;
            text.Append(pair.Key).Append('|')
                .Append(entry.Snapshot.Percent?.ToString(CultureInfo.InvariantCulture) ?? string.Empty).Append('|')
                .Append(entry.Snapshot.IsCharging ? '1' : '0').Append('|')
                .Append(entry.StoredAtUtc.Ticks.ToString(CultureInfo.InvariantCulture)).Append('|')
                .Append(entry.HasAttemptedHandsFree ? '1' : '0').Append('\n');
        }

        File.WriteAllText(_path!, text.ToString());
    }

    private static Dictionary<string, Entry> NewDictionary()
    {
        return new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
    }

    private sealed class Entry
    {
        public Entry(SharedGattBatterySnapshot snapshot, DateTime storedAtUtc, bool hasAttemptedHandsFree)
        {
            Snapshot = snapshot;
            StoredAtUtc = storedAtUtc;
            HasAttemptedHandsFree = hasAttemptedHandsFree;
        }

        public SharedGattBatterySnapshot Snapshot { get; }
        public DateTime StoredAtUtc { get; }
        public bool HasAttemptedHandsFree { get; }
    }
}
