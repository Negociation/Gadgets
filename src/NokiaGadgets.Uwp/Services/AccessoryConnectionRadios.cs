using System;
using System.Linq;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Runtime.Services;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class DesktopAccessoryConnectionRadio : IAccessoryConnectionRadio, IAccessoryRemovalRadio
    {
        public bool UsesDeviceSessions => true;

        public Task ConnectAsync(string bluetoothAddress, bool isLowEnergy)
        {
            return WinRtBluetoothRadioBridge.ApplyAsync(BluetoothRadioAction.Connect, bluetoothAddress);
        }

        public Task DisconnectAsync(string bluetoothAddress, bool isLowEnergy)
        {
            return WinRtBluetoothRadioBridge.ApplyAsync(
                isLowEnergy ? BluetoothRadioAction.ReleaseBle : BluetoothRadioAction.Disconnect,
                bluetoothAddress);
        }

        public Task<bool> IsReportedConnectedAsync(string bluetoothAddress)
        {
            return Task.FromResult(false);
        }

        public Task DisconnectRemovedDeviceAsync(string bluetoothAddress, bool isLowEnergy)
        {
            return WinRtBluetoothRadioBridge.ApplyAsync(
                isLowEnergy ? BluetoothRadioAction.ReleaseBle : BluetoothRadioAction.DisconnectRemovedDevice,
                bluetoothAddress);
        }
    }

    public class MobileAccessoryConnectionRadio : IAccessoryConnectionRadio, IAccessoryRemovalRadio
    {
        public bool UsesDeviceSessions => false;

        public Task ConnectAsync(string bluetoothAddress, bool isLowEnergy)
        {
            WinRtBtRadioController.Connect(bluetoothAddress);
            return Task.CompletedTask;
        }

        public Task DisconnectAsync(string bluetoothAddress, bool isLowEnergy)
        {
            WinRtBtRadioController.Disconnect(bluetoothAddress);
            return Task.CompletedTask;
        }

        public virtual Task<bool> IsReportedConnectedAsync(string bluetoothAddress)
        {
            return Task.FromResult(false);
        }

        public Task DisconnectRemovedDeviceAsync(string bluetoothAddress, bool isLowEnergy)
        {
            return DisconnectAsync(bluetoothAddress, isLowEnergy);
        }
    }

    public sealed class ModernMobileAccessoryConnectionRadio : MobileAccessoryConnectionRadio
    {
        public override async Task<bool> IsReportedConnectedAsync(string bluetoothAddress)
        {
            var files = await WinRtDeviceHubDropReader.ReadAsync().ConfigureAwait(true);
            return files.Any(file =>
                file.IsConnected
                && string.Equals(file.BluetoothAddress, bluetoothAddress, StringComparison.OrdinalIgnoreCase));
        }
    }
}
