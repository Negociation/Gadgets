using System.Globalization;
using System.Text;
namespace NokiaGadgets.Core;

public sealed class DeviceHubEvent
{
    public const string Connected = "connected";
    public const string Disconnected = "disconnected";
    public const string LowBattery = "lowbattery";

    private DeviceHubEvent(uint sequence, string kind, DateTimeOffset? occurredAt, DeviceHubDeviceFile device)
    {
        Sequence = sequence;
        Kind = kind;
        OccurredAt = occurredAt;
        IsCharging = device.IsCharging;
        Notice = new AccessoryChangeNotice(device.BluetoothAddress, device.Name, device.IsConnected, device.BatteryPercent);
    }

    public uint Sequence { get; }
    public string Kind { get; }
    public DateTimeOffset? OccurredAt { get; }
    public bool IsCharging { get; }
    public AccessoryChangeNotice Notice { get; }

    public static DeviceHubEvent? TryParse(string? payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
        {
            return null;
        }

        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var raw in payload!.Split('\n'))
        {
            var line = raw.TrimEnd('\r');
            var separator = line.IndexOf('|');
            if (separator > 0)
            {
                fields[line.Substring(0, separator)] = line.Substring(separator + 1);
            }
        }

        if (!fields.TryGetValue("end", out var end) || end != "1"
            || !fields.TryGetValue("seq", out var sequenceText)
            || !uint.TryParse(sequenceText, NumberStyles.None, CultureInfo.InvariantCulture, out var sequence)
            || sequence == 0
            || !fields.TryGetValue("event", out var kind)
            || (kind != Connected && kind != Disconnected && kind != LowBattery))
        {
            return null;
        }

        var device = DeviceHubDeviceFile.TryParse(payload);
        if (device is null)
        {
            return null;
        }

        DateTimeOffset? occurredAt = null;
        if (fields.TryGetValue("time", out var time)
            && long.TryParse(time, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var fileTime))
        {
            try
            {
                occurredAt = DateTimeOffset.FromFileTime(fileTime);
            }
            catch (ArgumentOutOfRangeException)
            {
                occurredAt = null;
            }
        }

        return new DeviceHubEvent(sequence, kind, occurredAt, device);
    }
}

public sealed class DeviceHubEventQueue
{
    public const string FolderName = "devicehub-events";
    public const string CursorFileName = "devicehub-events-cursor.txt";
    private const string Extension = ".evt";

    private readonly string[] _folders;
    private readonly string _cursorPath;

    public DeviceHubEventQueue(IEnumerable<string> folders, string cursorPath)
    {
        _folders = (folders ?? throw new ArgumentNullException(nameof(folders))).ToArray();
        _cursorPath = cursorPath ?? throw new ArgumentNullException(nameof(cursorPath));
    }

    public IReadOnlyList<DeviceHubEvent> ReadPending()
    {
        var cursor = LoadCursor();
        var events = new SortedDictionary<uint, DeviceHubEvent?>();
        foreach (var folder in _folders)
        {
            ReadFolder(folder, cursor.Last, events);
        }

        var pending = new List<DeviceHubEvent>();
        var expected = cursor.Last + 1;
        foreach (var pair in events)
        {
            if (pair.Value is null)
            {
                break;
            }

            // The service retains only recent events, so the first available event may follow a removed range.
            if (pair.Key != expected && pending.Count > 0)
            {
                break;
            }

            pending.Add(pair.Value);
            expected = pair.Key + 1;
        }

        return pending;
    }

    public void Acknowledge(DeviceHubEvent item)
    {
        var cursor = LoadCursor();
        cursor.Last = item.Sequence;
        cursor.Devices[item.Notice.BluetoothAddress] = item.Sequence;

        var text = new StringBuilder();
        text.Append("last|").Append(cursor.Last.ToString(CultureInfo.InvariantCulture)).Append('\n');
        foreach (var pair in cursor.Devices)
        {
            text.Append("device|").Append(pair.Key).Append('|')
                .Append(pair.Value.ToString(CultureInfo.InvariantCulture)).Append('\n');
        }

        var temporary = _cursorPath + ".tmp";
        File.WriteAllText(temporary, text.ToString());
        if (File.Exists(_cursorPath))
        {
            File.Replace(temporary, _cursorPath, null);
        }
        else
        {
            File.Move(temporary, _cursorPath);
        }
    }

    private static void ReadFolder(string folder, uint last, IDictionary<uint, DeviceHubEvent?> events)
    {
        string[] files;
        try
        {
            if (!Directory.Exists(folder))
            {
                return;
            }

            files = Directory.GetFiles(folder, "*" + Extension);
        }
        catch (IOException)
        {
            return;
        }
        catch (UnauthorizedAccessException)
        {
            return;
        }

        foreach (var file in files)
        {
            var name = Path.GetFileNameWithoutExtension(file);
            if (!uint.TryParse(name, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var sequence)
                || sequence <= last)
            {
                continue;
            }

            DeviceHubEvent? parsed = null;
            try
            {
                parsed = DeviceHubEvent.TryParse(ReadShared(file));
            }
            catch (IOException)
            {
                // The other copy may already be complete; otherwise the next poll retries.
            }
            catch (UnauthorizedAccessException)
            {
                // The mailbox and LocalState are independent copies.
            }

            if (parsed != null && parsed.Sequence != sequence)
            {
                parsed = null;
            }

            if (!events.TryGetValue(sequence, out var existing) || existing is null)
            {
                events[sequence] = parsed;
            }
        }
    }

    private static string ReadShared(string path)
    {
        using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
        using (var reader = new StreamReader(stream, Encoding.UTF8))
        {
            return reader.ReadToEnd();
        }
    }

    private Cursor LoadCursor()
    {
        var cursor = new Cursor();
        if (!File.Exists(_cursorPath))
        {
            return cursor;
        }

        foreach (var line in File.ReadAllLines(_cursorPath))
        {
            var fields = line.Split('|');
            if (fields.Length == 2 && fields[0] == "last"
                && uint.TryParse(fields[1], NumberStyles.None, CultureInfo.InvariantCulture, out var last))
            {
                cursor.Last = last;
            }
            else if (fields.Length == 3 && fields[0] == "device"
                && uint.TryParse(fields[2], NumberStyles.None, CultureInfo.InvariantCulture, out var sequence))
            {
                cursor.Devices[fields[1]] = sequence;
            }
        }

        return cursor;
    }

    private sealed class Cursor
    {
        public uint Last { get; set; }
        public Dictionary<string, uint> Devices { get; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
