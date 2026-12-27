using System.Threading.Tasks;
using NokiaGadgets.Core;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class DesktopAccessoryConnectionRadio : IAccessoryConnectionRadio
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
    }

    public sealed class MobileAccessoryConnectionRadio : IAccessoryConnectionRadio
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
    }
}
