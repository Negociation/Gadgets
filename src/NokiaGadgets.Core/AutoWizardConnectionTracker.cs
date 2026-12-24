using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public sealed class AutoWizardConnectionTracker
{
    private readonly Dictionary<string, bool> _connected = new(StringComparer.OrdinalIgnoreCase);
    private bool _primed;

    public void Prime(IEnumerable<AutoWizardDeviceSnapshot> devices)
    {
        _connected.Clear();
        foreach (var device in devices ?? Array.Empty<AutoWizardDeviceSnapshot>())
        {
            var address = ConnectedDevice.NormalizeAddress(device.BluetoothAddress);
            _connected[address] = device.IsConnected;
        }

        _primed = true;
    }

    public IReadOnlyList<string> Observe(IEnumerable<AutoWizardDeviceSnapshot> devices, bool settingEnabled)
    {
        var snapshots = (devices ?? Array.Empty<AutoWizardDeviceSnapshot>()).ToList();
        if (!_primed)
        {
            Prime(snapshots);
            return Array.Empty<string>();
        }

        var launched = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var device in snapshots)
        {
            var address = ConnectedDevice.NormalizeAddress(device.BluetoothAddress);
            seen.Add(address);
            var wasConnected = _connected.TryGetValue(address, out var previous) && previous;
            _connected[address] = device.IsConnected;
            if (wasConnected || !device.IsConnected)
            {
                continue;
            }

            if (AutoWizardPolicy.ShouldLaunch(
                    settingEnabled,
                    device.IsConnected,
                    device.OobeCompleted,
                    device.Hidden,
                    device.Name,
                    device.IsBluetoothAudio))
            {
                launched.Add(address);
            }
        }

        foreach (var address in _connected.Keys.ToList())
        {
            if (!seen.Contains(address))
            {
                _connected[address] = false;
            }
        }

        return launched;
    }
}
