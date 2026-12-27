using System.Globalization;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public enum TreasureTagAlertSource
{
    Foreground,
    Background
}

public interface ITreasureTagAlertDeduplicator
{
    bool TryClaim(string bluetoothAddress, TreasureTagAlertKind kind, DateTimeOffset now);
}

// Foreground and background processes can receive the same GATT notification.
// Each delivery is paired with one delivery from the other source.
public sealed class FileTreasureTagAlertDeduplicator : ITreasureTagAlertDeduplicator
{
    private const string LockFileName = "treasure-tag-alerts.lock";
    private const string Shown = "Shown";
    private static readonly TimeSpan CrossSourceWindow = TimeSpan.FromSeconds(10);

    private readonly string _folder;
    private readonly TreasureTagAlertSource _source;

    public FileTreasureTagAlertDeduplicator(string folder, TreasureTagAlertSource source)
    {
        _folder = folder ?? throw new ArgumentNullException(nameof(folder));
        _source = source;
    }

    public static string PathFor(string folder, string bluetoothAddress)
    {
        var address = ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty);
        return Path.Combine(folder, "treasure-tag-alerts-" + address + ".txt");
    }

    public static void Forget(string folder, string bluetoothAddress)
    {
        var path = PathFor(folder, bluetoothAddress);
        if (!File.Exists(path))
        {
            return;
        }

        using (CreateLock(folder).Acquire())
        {
            File.Delete(path);
        }
    }

    public bool TryClaim(string bluetoothAddress, TreasureTagAlertKind kind, DateTimeOffset now)
    {
        var path = PathFor(_folder, bluetoothAddress);
        using (CreateLock(_folder).Acquire())
        {
            var entries = Read(path)
                .Where(entry => IsRecent(entry, now))
                .ToList();
            var kindName = kind.ToString();
            var sourceName = _source.ToString();

            var counterpart = entries.FindIndex(entry =>
                entry.Kind == kindName
                && entry.Source != Shown
                && entry.Source != sourceName);
            if (counterpart >= 0)
            {
                entries.RemoveAt(counterpart);
                Write(path, entries);
                return false;
            }

            entries.Add(new Entry(kindName, sourceName, now));
            var debounced = entries.Any(entry => entry.Kind == kindName && entry.Source == Shown);
            if (!debounced)
            {
                entries.Add(new Entry(kindName, Shown, now));
            }

            Write(path, entries);
            return !debounced;
        }
    }

    private static bool IsRecent(Entry entry, DateTimeOffset now)
    {
        var elapsed = now - entry.Time;
        var window = entry.Source == Shown ? TreasureTagAlertPolicy.DebounceWindow : CrossSourceWindow;
        return elapsed >= TimeSpan.Zero && elapsed < window;
    }

    private static FileAccessoryNotificationLock CreateLock(string folder)
    {
        return new FileAccessoryNotificationLock(Path.Combine(folder, LockFileName));
    }

    private static List<Entry> Read(string path)
    {
        var entries = new List<Entry>();
        if (!File.Exists(path))
        {
            return entries;
        }

        foreach (var line in File.ReadAllLines(path))
        {
            var parts = line.Split('|');
            if (parts.Length == 3
                && long.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks)
                && ticks >= DateTimeOffset.MinValue.Ticks
                && ticks <= DateTimeOffset.MaxValue.Ticks)
            {
                entries.Add(new Entry(parts[0], parts[1], new DateTimeOffset(ticks, TimeSpan.Zero)));
            }
        }

        return entries;
    }

    private static void Write(string path, IEnumerable<Entry> entries)
    {
        File.WriteAllLines(
            path,
            entries.Select(entry =>
                entry.Kind + "|" + entry.Source + "|"
                + entry.Time.UtcTicks.ToString(CultureInfo.InvariantCulture)));
    }

    private sealed class Entry
    {
        public Entry(string kind, string source, DateTimeOffset time)
        {
            Kind = kind;
            Source = source;
            Time = time;
        }

        public string Kind { get; }
        public string Source { get; }
        public DateTimeOffset Time { get; }
    }
}
