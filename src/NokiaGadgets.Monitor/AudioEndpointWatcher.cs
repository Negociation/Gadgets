using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using Windows.Devices.Enumeration;
using Windows.Storage;

namespace NokiaGadgets.Monitor;

internal sealed class AudioEndpointWatcher
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromSeconds(2);
    private static readonly string[] RenderInterfaceGuids =
    {
        "{E6327CAD-DCEC-4949-AE8A-991E976A79D2}",
        "{934BD8A8-A593-445A-9E1D-A915FFACA629}"
    };

    private const string CaptureInterfaceGuid = "{2EEF81BE-33FA-4800-9670-1CD474972C3F}";

    private readonly AppServiceNoticeClient _client;
    private readonly SqliteDeviceStore _store;

    public AudioEndpointWatcher(AppServiceNoticeClient client)
    {
        _client = client;
        _store = MonitorDeviceStoreFactory.Create();
    }

    public async Task RunAsync()
    {
        await _store.InitializeAsync().ConfigureAwait(false);
        while (Program.ShouldKeepRunning())
        {
            try
            {
                if (Program.ShouldWatchAccessories())
                {
                    await ObserveAsync().ConfigureAwait(false);
                }
            }
            catch (Exception exception)
            {
                Program.WriteError(exception);
            }

            await Task.Delay(RefreshInterval).ConfigureAwait(false);
        }
    }

    private async Task ObserveAsync()
    {
        var token = await _store.CaptureDeletionTokenAsync().ConfigureAwait(false);
        var endpoints = await ListEndpointsAsync().ConfigureAwait(false);
        var stored = (await _store.LoadAsync().ConfigureAwait(false)).ToList();
        var merged = GenericAudioDiscovery.MergeWiredIntoStored(stored, endpoints).ToList();
        if (SameListing(stored, merged)
            && !await _store.NeedsWiredDeletionUpdateAsync(merged).ConfigureAwait(false))
        {
            return;
        }

        var saved = await _store.SaveWiredScanAsync(merged, token).ConfigureAwait(false);
        var hiddenAfter = new HashSet<string>(
            await _store.LoadHiddenAddressesAsync().ConfigureAwait(false),
            StringComparer.OrdinalIgnoreCase);
        foreach (var device in saved.Where(item => item.AudioLink == AudioLink.Wired))
        {
            if (hiddenAfter.Contains(device.BluetoothAddress))
            {
                continue;
            }

            var previous = stored.FirstOrDefault(item =>
                string.Equals(item.BluetoothAddress, device.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
            if (previous != null && previous.IsConnected == device.IsConnected)
            {
                continue;
            }

            Program.WriteTrace(device.BluetoothAddress + " wired connected=" + device.IsConnected);
            await _client.SendAsync(new AccessoryChangeNotice(
                device.BluetoothAddress,
                device.Name,
                device.IsConnected,
                device.BatteryPercent)).ConfigureAwait(false);
        }
    }

    private static bool SameListing(IReadOnlyList<ConnectedDevice> left, IReadOnlyList<ConnectedDevice> right)
    {
        if (left.Count != right.Count)
        {
            return false;
        }

        foreach (var device in right)
        {
            var previous = left.FirstOrDefault(item =>
                string.Equals(item.BluetoothAddress, device.BluetoothAddress, StringComparison.OrdinalIgnoreCase));
            if (previous == null
                || previous.IsConnected != device.IsConnected
                || previous.AudioLink != device.AudioLink
                || previous.HasMicrophone != device.HasMicrophone
                || !string.Equals(previous.Name, device.Name, StringComparison.Ordinal))
            {
                return false;
            }
        }

        return true;
    }

    private static async Task<IReadOnlyList<AudioEndpointSnapshot>> ListEndpointsAsync()
    {
        var endpoints = new List<AudioEndpointSnapshot>();
        foreach (var guid in RenderInterfaceGuids)
        {
            endpoints.AddRange(await FindAsync(guid, isRender: true).ConfigureAwait(false));
        }

        endpoints.AddRange(await FindAsync(CaptureInterfaceGuid, isRender: false).ConfigureAwait(false));
        return endpoints;
    }

    private static async Task<IReadOnlyList<AudioEndpointSnapshot>> FindAsync(string interfaceGuid, bool isRender)
    {
        var found = await DeviceInformation.FindAllAsync(
            "System.Devices.InterfaceClassGuid:=\"" + interfaceGuid + "\"");
        var endpoints = new List<AudioEndpointSnapshot>(found.Count);
        foreach (var item in found)
        {
            endpoints.Add(new AudioEndpointSnapshot(item.Id, item.Name, isRender, item.IsEnabled));
        }

        return endpoints;
    }
}
