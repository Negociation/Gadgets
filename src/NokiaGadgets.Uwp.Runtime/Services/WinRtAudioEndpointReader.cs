using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.Devices.Enumeration;
using Windows.Media.Devices;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtAudioEndpointReader
    {
        private static readonly string[] RenderInterfaceGuids =
        {
            "{E6327CAD-DCEC-4949-AE8A-991E976A79D2}",
            "{934BD8A8-A593-445A-9E1D-A915FFACA629}"
        };

        private const string CaptureInterfaceGuid = "{2EEF81BE-33FA-4800-9670-1CD474972C3F}";

        public async Task<AccessoryMediaStatus> ReadAsync(string deviceName, AccessoryProfile profile)
        {
            var endpoints = await ListAsync().ConfigureAwait(true);
            return AccessoryMediaResolver.Resolve(
                deviceName,
                profile,
                endpoints,
                MediaDevice.GetDefaultAudioRenderId(AudioDeviceRole.Default),
                MediaDevice.GetDefaultAudioCaptureId(AudioDeviceRole.Default));
        }

        public static async Task<IReadOnlyList<AudioEndpointSnapshot>> ListAsync()
        {
            var endpoints = new List<AudioEndpointSnapshot>();
            foreach (var guid in RenderInterfaceGuids)
            {
                endpoints.AddRange(await FindAsync(guid, isRender: true));
            }

            endpoints.AddRange(await FindAsync(CaptureInterfaceGuid, isRender: false));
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
}
