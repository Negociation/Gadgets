using System.Security.Cryptography;
using System.Text;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class GenericAudioDiscovery
{
    private const uint MajorDeviceClassMask = 0x1F00;
    private const uint AudioVideoMajorClass = 0x0400;
    private const string WiredPrefix = "AUDIO:";

    public static bool IsBluetoothAudio(uint? classOfDevice, bool hasHandsFree, bool hasAudioEndpoint)
    {
        if (hasHandsFree || hasAudioEndpoint)
        {
            return true;
        }

        return classOfDevice is uint value && (value & MajorDeviceClassMask) == AudioVideoMajorClass;
    }

    public static bool IsPhysicalWiredAudio(string? endpointName, string? endpointId)
    {
        var name = endpointName ?? string.Empty;
        var id = endpointId ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name) || IsBluetoothEndpoint(name, id) || IsInternalOrVirtual(name, id))
        {
            return false;
        }

        if (Contains(id, "USB") || Contains(name, "USB"))
        {
            return true;
        }

        return Contains(name, "Headphones")
            || Contains(name, "Headset")
            || Contains(name, "Fone")
            || Contains(name, "Auriculares")
            || Contains(name, "Microphone")
            || Contains(name, "Microfone");
    }

    public static string WiredIdentity(string endpointId)
    {
        var raw = (endpointId ?? string.Empty).Trim().ToUpperInvariant();
        using (var sha = SHA256.Create())
        {
            var hash = sha.ComputeHash(Encoding.UTF8.GetBytes(raw));
            var hex = BitConverter.ToString(hash).Replace("-", string.Empty);
            return ConnectedDevice.NormalizeAddress(WiredPrefix + hex.Substring(0, 16));
        }
    }

    public static bool IsWiredIdentity(string? address)
    {
        return !string.IsNullOrWhiteSpace(address)
            && address!.StartsWith(WiredPrefix, StringComparison.OrdinalIgnoreCase);
    }

    public static IReadOnlyList<ConnectedDevice> Merge(
        IEnumerable<ConnectedDevice> bluetoothDevices,
        IEnumerable<AudioEndpointSnapshot> endpoints,
        IEnumerable<string> handsFreeAddresses,
        IReadOnlyDictionary<string, uint> classOfDeviceByAddress)
    {
        var devices = (bluetoothDevices ?? Array.Empty<ConnectedDevice>()).ToList();
        var endpointList = (endpoints ?? Array.Empty<AudioEndpointSnapshot>()).ToList();
        var handsFree = new HashSet<string>(
            (handsFreeAddresses ?? Array.Empty<string>()).Select(ConnectedDevice.NormalizeAddress),
            StringComparer.OrdinalIgnoreCase);
        var classes = classOfDeviceByAddress ?? new Dictionary<string, uint>();

        var marked = new List<ConnectedDevice>(devices.Count);
        foreach (var device in devices)
        {
            var matched = endpointList.Where(endpoint => BelongsToBluetoothDevice(endpoint.Name, device.Name)).ToList();
            classes.TryGetValue(device.BluetoothAddress, out var classOfDevice);
            var hasClass = classes.ContainsKey(device.BluetoothAddress);
            var isAudio = IsBluetoothAudio(
                hasClass ? classOfDevice : null,
                handsFree.Contains(device.BluetoothAddress),
                matched.Count > 0);
            if (!isAudio)
            {
                marked.Add(device.AudioLink == AudioLink.None ? device : device.WithAudio(AudioLink.None, false));
                continue;
            }

            marked.Add(device.WithAudio(AudioLink.Bluetooth, matched.Any(endpoint => !endpoint.IsRender) || handsFree.Contains(device.BluetoothAddress)));
        }

        foreach (var group in WiredGroups(endpointList, marked))
        {
            marked.Add(group);
        }

        return marked;
    }

    public static IReadOnlyList<ConnectedDevice> MergeWiredIntoStored(
        IEnumerable<ConnectedDevice> stored,
        IEnumerable<AudioEndpointSnapshot> endpoints)
    {
        var endpointList = (endpoints ?? Array.Empty<AudioEndpointSnapshot>()).ToList();
        var kept = new List<ConnectedDevice>();
        foreach (var device in stored ?? Array.Empty<ConnectedDevice>())
        {
            if (device.AudioLink == AudioLink.Wired || IsWiredIdentity(device.BluetoothAddress))
            {
                continue;
            }

            if (!ConnectedDevice.IsBluetoothAddress(device.BluetoothAddress))
            {
                kept.Add(device);
                continue;
            }

            var matched = endpointList.Where(endpoint => BelongsToBluetoothDevice(endpoint.Name, device.Name)).ToList();
            if (matched.Count == 0)
            {
                kept.Add(device);
                continue;
            }

            kept.Add(device.WithAudio(
                AudioLink.Bluetooth,
                device.HasMicrophone || matched.Any(endpoint => !endpoint.IsRender)));
        }

        kept.AddRange(WiredGroups(endpointList, kept));
        return kept;
    }

    private static IEnumerable<ConnectedDevice> WiredGroups(
        IReadOnlyList<AudioEndpointSnapshot> endpoints,
        IReadOnlyList<ConnectedDevice> bluetoothDevices)
    {
        var wired = endpoints
            .Where(endpoint => IsPhysicalWiredAudio(endpoint.Name, endpoint.Id))
            .Where(endpoint => bluetoothDevices.All(device => !BelongsToBluetoothDevice(endpoint.Name, device.Name)))
            .GroupBy(GroupKey, StringComparer.OrdinalIgnoreCase);

        foreach (var group in wired)
        {
            var render = group.FirstOrDefault(endpoint => endpoint.IsRender);
            if (render == null)
            {
                continue;
            }

            yield return ConnectedDevice.Create(
                WiredIdentity(render.Id),
                render.Name,
                group.Any(endpoint => endpoint.IsEnabled),
                audioLink: AudioLink.Wired,
                hasMicrophone: group.Any(endpoint => !endpoint.IsRender));
        }
    }

    private static string GroupKey(AudioEndpointSnapshot endpoint)
    {
        var name = endpoint.Name ?? string.Empty;
        var start = name.LastIndexOf('(');
        var end = name.LastIndexOf(')');
        if (start >= 0 && end > start)
        {
            return name.Substring(start + 1, end - start - 1).Trim();
        }

        return string.IsNullOrWhiteSpace(endpoint.Id) ? name : endpoint.Id;
    }

    private static bool BelongsToBluetoothDevice(string endpointName, string deviceName)
    {
        var token = (deviceName ?? string.Empty).Trim();
        return token.Length > 0
            && (endpointName ?? string.Empty).IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsBluetoothEndpoint(string name, string id)
    {
        return Contains(id, "BTHENUM")
            || Contains(id, "BTHHFENUM")
            || Contains(id, "BTHLEENUM")
            || Contains(name, "Hands-Free")
            || Contains(name, "Bluetooth");
    }

    private static bool IsInternalOrVirtual(string name, string id)
    {
        return Contains(name, "HDMI")
            || Contains(name, "Display Audio")
            || Contains(name, "DisplayPort")
            || Contains(name, "NVIDIA")
            || Contains(name, "AMD High Definition")
            || Contains(name, "Stereo Mix")
            || Contains(name, "Mixagem")
            || Contains(name, "Virtual")
            || Contains(name, "Cable")
            || Contains(id, "HDMI")
            || (IsOnboardSpeaker(name) && !Contains(name, "USB") && !Contains(id, "USB"));
    }

    private static bool IsOnboardSpeaker(string name)
    {
        return Contains(name, "Alto-falantes")
            || Contains(name, "Speakers")
            || Contains(name, "Realtek High Definition");
    }

    private static bool Contains(string value, string token)
    {
        return value.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
