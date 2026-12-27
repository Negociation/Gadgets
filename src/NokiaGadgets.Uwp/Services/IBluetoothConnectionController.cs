using System.Threading.Tasks;

namespace NokiaGadgets.Uwp.Services
{
    public interface IBluetoothConnectionController
    {
        Task ConnectAsync(string bluetoothAddress);

        Task DisconnectAsync(string bluetoothAddress);

        Task DisconnectRemovedDeviceAsync(string bluetoothAddress);
    }
}
