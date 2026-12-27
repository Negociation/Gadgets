using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;

namespace NokiaGadgets.Uwp.Services
{
    public interface IBluetoothScanSource
    {
        string Name { get; }
        bool UsesDeviceHub { get; }
        Task<IReadOnlyList<DeviceHubDeviceFile>> ReadDeviceHubAsync();
        IReadOnlyList<ConnectedDevice> Apply(
            IReadOnlyList<ConnectedDevice> devices,
            IReadOnlyList<DeviceHubDeviceFile> files);
    }

    public sealed class DesktopBluetoothScanSource : IBluetoothScanSource
    {
        public string Name => "Desktop";
        public bool UsesDeviceHub => false;

        public Task<IReadOnlyList<DeviceHubDeviceFile>> ReadDeviceHubAsync()
        {
            return Task.FromResult<IReadOnlyList<DeviceHubDeviceFile>>(Array.Empty<DeviceHubDeviceFile>());
        }

        public IReadOnlyList<ConnectedDevice> Apply(
            IReadOnlyList<ConnectedDevice> devices,
            IReadOnlyList<DeviceHubDeviceFile> files)
        {
            return devices;
        }
    }

    public sealed class LegacyMobileBluetoothScanSource : IBluetoothScanSource
    {
        public string Name => "MobileLegacy";
        public bool UsesDeviceHub => false;

        public Task<IReadOnlyList<DeviceHubDeviceFile>> ReadDeviceHubAsync()
        {
            return Task.FromResult<IReadOnlyList<DeviceHubDeviceFile>>(Array.Empty<DeviceHubDeviceFile>());
        }

        public IReadOnlyList<ConnectedDevice> Apply(
            IReadOnlyList<ConnectedDevice> devices,
            IReadOnlyList<DeviceHubDeviceFile> files)
        {
            return devices;
        }
    }

    public sealed class DeviceHubBluetoothScanSource : IBluetoothScanSource
    {
        public string Name => "MobileModern";
        public bool UsesDeviceHub => true;

        public Task<IReadOnlyList<DeviceHubDeviceFile>> ReadDeviceHubAsync()
        {
            return WinRtDeviceHubDropReader.ReadAsync();
        }

        public IReadOnlyList<ConnectedDevice> Apply(
            IReadOnlyList<ConnectedDevice> devices,
            IReadOnlyList<DeviceHubDeviceFile> files)
        {
            return DeviceHubBatteryMerge.ApplyAuthoritative(devices, files);
        }
    }
}
