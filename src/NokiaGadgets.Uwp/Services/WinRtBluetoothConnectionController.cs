using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Runtime.Services;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Devices.Bluetooth.Rfcomm;
using Windows.Networking.Sockets;
using Windows.Storage;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class WinRtBluetoothConnectionController : IBluetoothConnectionController
    {
        private readonly Dictionary<string, StreamSocket> _classicSockets =
            new Dictionary<string, StreamSocket>(StringComparer.OrdinalIgnoreCase);

        private static readonly TimeSpan GattReleaseDelay = TimeSpan.FromMilliseconds(500);
        private const int DisconnectPollAttempts = 20;

        private readonly IAccessoryConnectionRadio _radio;

        public WinRtBluetoothConnectionController(IAccessoryConnectionRadio radio)
        {
            _radio = radio ?? throw new ArgumentNullException(nameof(radio));
        }

        public async Task ConnectAsync(string bluetoothAddress)
        {
            var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            if (!ConnectedDevice.IsBluetoothAddress(normalized))
            {
                return;
            }

            var address = ParseAddress(normalized);
            BluetoothDisconnectHoldStore.Remove(ApplicationData.Current.LocalFolder.Path, normalized);
            BluetoothManualDisconnectStore.Remove(ApplicationData.Current.LocalFolder.Path, normalized);
            var useOemRadio = !_radio.UsesDeviceSessions;
            var ble = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
            var classic = await BluetoothDevice.FromBluetoothAddressAsync(address);
            try
            {
                if (ble == null && classic == null)
                {
                    throw new InvalidOperationException("Aparelho Bluetooth não encontrado.");
                }

                if (ble != null && !useOemRadio)
                {
                    var session = await WinRtGattSessions.OpenAsync(ble).ConfigureAwait(true);
                    if (session != null)
                    {
                        session.MaintainConnection = true;
                    }
                }

                if (useOemRadio)
                {
                    await _radio.ConnectAsync(normalized, ble != null && classic == null).ConfigureAwait(true);
                    await Task.Delay(TimeSpan.FromMilliseconds(1200)).ConfigureAwait(true);
                }
                else if (classic != null)
                {
                    try
                    {
                        await _radio.ConnectAsync(normalized, false).ConfigureAwait(true);
                        await Task.Delay(TimeSpan.FromMilliseconds(1200)).ConfigureAwait(true);
                    }
                    catch (Exception exception)
                    {
                        RuntimeExceptionLog.Write("WinRtBluetoothConnectionController.ConnectClassic", exception);
                        if (ble == null)
                        {
                            throw;
                        }
                    }

                    await OpenClassicSocketAsync(normalized, classic).ConfigureAwait(true);
                }
            }
            finally
            {
                if (ble != null)
                {
                    ble.Dispose();
                }

                if (classic != null)
                {
                    classic.Dispose();
                }

                WinRtTreasureTagBackground.RequestSynchronization();
            }
        }

        public Task DisconnectAsync(string bluetoothAddress)
        {
            return DisconnectCoreAsync(bluetoothAddress, removing: false);
        }

        public async Task DisconnectRemovedDeviceAsync(string bluetoothAddress)
        {
            var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            if (!ConnectedDevice.IsBluetoothAddress(normalized))
            {
                return;
            }

            var folder = ApplicationData.Current.LocalFolder.Path;
            try
            {
                var mocks = await ReadMockDevicesAsync().ConfigureAwait(true);
                if (BluetoothMockDeviceCatalog.Contains(mocks, normalized))
                {
                    return;
                }

                await DisconnectCoreAsync(normalized, removing: true).ConfigureAwait(true);
            }
            finally
            {
                // A removed device starts fresh when it reconnects later.
                BluetoothDisconnectHoldStore.Remove(folder, normalized);
                BluetoothManualDisconnectStore.Remove(folder, normalized);
            }
        }

        private async Task DisconnectCoreAsync(string bluetoothAddress, bool removing)
        {
            var normalized = ConnectedDevice.NormalizeAddress(bluetoothAddress);
            if (!ConnectedDevice.IsBluetoothAddress(normalized))
            {
                return;
            }

            StreamSocket socket;
            if (_classicSockets.TryGetValue(normalized, out socket))
            {
                socket.Dispose();
                _classicSockets.Remove(normalized);
            }

            var address = ParseAddress(normalized);
            var folder = ApplicationData.Current.LocalFolder.Path;
            var removalRadio = _radio as IAccessoryRemovalRadio;
            var useOemRadio = !_radio.UsesDeviceSessions;
            BluetoothLEDevice ble = null;
            BluetoothDevice classic = null;
            Exception radioError = null;
            var verifyDeviceHub = false;

            BluetoothDisconnectHoldStore.Add(folder, normalized);
            try
            {
                ReleaseLocalConnections(normalized);
                if (removing)
                {
                    await WinRtBluetoothRadioMonitor.Shared.RefreshNowAsync().ConfigureAwait(true);
                    if (!WinRtBluetoothRadioMonitor.Shared.IsOn)
                    {
                        BluetoothDisconnectHoldStore.Remove(folder, normalized);
                        return;
                    }
                }

                ble = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
                classic = await BluetoothDevice.FromBluetoothAddressAsync(address);
                var bleConnected = ble != null && ble.ConnectionStatus == BluetoothConnectionStatus.Connected;
                var classicConnected = classic != null && classic.ConnectionStatus == BluetoothConnectionStatus.Connected;
                var deviceHubConnected = removalRadio != null
                    && await removalRadio.IsReportedConnectedAsync(normalized).ConfigureAwait(true);
                verifyDeviceHub = deviceHubConnected && !bleConnected && !classicConnected;

                if (ble == null && classic == null && !deviceHubConnected)
                {
                    if (removing)
                    {
                        BluetoothDisconnectHoldStore.Remove(folder, normalized);
                        return;
                    }

                    throw new InvalidOperationException("Aparelho Bluetooth não encontrado.");
                }

                var plan = BluetoothDisconnectPlan.For(bleConnected, classicConnected, deviceHubConnected);
                if (!plan.DisconnectBle && !plan.DisconnectClassic)
                {
                    BluetoothDisconnectHoldStore.Remove(folder, normalized);
                    return;
                }

                if (plan.DisconnectBle || verifyDeviceHub)
                {
                    await ReleaseGattSessionAsync(ble).ConfigureAwait(true);
                    // Give released GATT objects time to close, as the legacy Gadgets app does.
                    await Task.Delay(GattReleaseDelay).ConfigureAwait(true);
                }

                if (plan.DisconnectBle)
                {
                    radioError = await TryDisconnectRadioAsync(normalized, true, removing).ConfigureAwait(true);
                }

                if (plan.DisconnectClassic && !(useOemRadio && plan.DisconnectBle))
                {
                    var classicError = await TryDisconnectRadioAsync(normalized, false, removing).ConfigureAwait(true);
                    radioError = radioError ?? classicError;
                }
            }
            catch
            {
                BluetoothDisconnectHoldStore.Remove(folder, normalized);
                throw;
            }
            finally
            {
                ble?.Dispose();
                classic?.Dispose();
            }

            var attempts = radioError == null ? DisconnectPollAttempts : 1;
            if (!await WaitUntilDisconnectedAsync(address, normalized, verifyDeviceHub ? removalRadio : null, attempts)
                    .ConfigureAwait(true))
            {
                BluetoothDisconnectHoldStore.Remove(folder, normalized);
                if (radioError != null)
                {
                    System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(radioError).Throw();
                }

                throw new InvalidOperationException("O acessório continua conectado.");
            }

            BluetoothDisconnectHoldStore.Remove(folder, normalized);
            if (!removing)
            {
                BluetoothManualDisconnectStore.Add(folder, normalized);
            }
        }

        private async Task<Exception> TryDisconnectRadioAsync(string normalized, bool isLowEnergy, bool removing)
        {
            try
            {
                if (removing && _radio is IAccessoryRemovalRadio removalRadio)
                {
                    await removalRadio.DisconnectRemovedDeviceAsync(normalized, isLowEnergy).ConfigureAwait(true);
                }
                else
                {
                    await _radio.DisconnectAsync(normalized, isLowEnergy).ConfigureAwait(true);
                }

                return null;
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBluetoothConnectionController.Disconnect", exception);
                return exception;
            }
        }

        private static void ReleaseLocalConnections(string normalized)
        {
            try
            {
                WinRtTreasureTagBackground.UnregisterDevice(normalized);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBluetoothConnectionController.ReleaseTreasureTagBackground", exception);
            }

            try
            {
                WinRtGattAccessoryClient.Release(normalized);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBluetoothConnectionController.ReleaseGatt", exception);
            }

            try
            {
                WinRtTreasureTagAlertWatcher.ReleaseDevice(normalized);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBluetoothConnectionController.ReleaseTreasureTag", exception);
            }
        }

        private static async Task ReleaseGattSessionAsync(BluetoothLEDevice ble)
        {
            if (ble == null)
            {
                return;
            }

            try
            {
                using (var session = await WinRtGattSessions.OpenAsync(ble).ConfigureAwait(true))
                {
                    if (session != null)
                    {
                        session.MaintainConnection = false;
                    }
                }
            }
            catch (Exception exception)
            {
                // The platform radio can still disconnect the accessory.
                RuntimeExceptionLog.Write("WinRtBluetoothConnectionController.ReleaseGattSession", exception);
            }
        }

        private static async Task<System.Collections.Generic.IReadOnlyList<ConnectedDevice>> ReadMockDevicesAsync()
        {
            var path = System.IO.Path.Combine(
                ApplicationData.Current.LocalFolder.Path,
                BluetoothMockDeviceCatalog.FileName);
            if (!System.IO.File.Exists(path))
            {
                return Array.Empty<ConnectedDevice>();
            }

            try
            {
                var text = await FileIO.ReadTextAsync(
                    await ApplicationData.Current.LocalFolder.GetFileAsync(BluetoothMockDeviceCatalog.FileName));
                return BluetoothMockDeviceCatalog.Parse(text);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBluetoothConnectionController.ReadMockDevices", exception);
                return Array.Empty<ConnectedDevice>();
            }
        }

        private static async Task<bool> WaitUntilDisconnectedAsync(
            ulong address,
            string normalized,
            IAccessoryRemovalRadio deviceHub,
            int attempts)
        {
            for (var attempt = 0; attempt < attempts; attempt++)
            {
                var ble = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
                var classic = await BluetoothDevice.FromBluetoothAddressAsync(address);
                try
                {
                    var bleConnected = ble != null && ble.ConnectionStatus == BluetoothConnectionStatus.Connected;
                    var classicConnected = classic != null && classic.ConnectionStatus == BluetoothConnectionStatus.Connected;
                    var deviceHubConnected = deviceHub != null
                        && await deviceHub.IsReportedConnectedAsync(normalized).ConfigureAwait(true);
                    if (BluetoothDisconnectListenPolicy.IsDisconnected(bleConnected, classicConnected)
                        && !deviceHubConnected)
                    {
                        return true;
                    }
                }
                finally
                {
                    ble?.Dispose();
                    classic?.Dispose();
                }

                await Task.Delay(TimeSpan.FromMilliseconds(250)).ConfigureAwait(true);
            }

            return false;
        }

        private async Task OpenClassicSocketAsync(string normalized, BluetoothDevice classic)
        {
            if (_classicSockets.ContainsKey(normalized))
            {
                return;
            }

            try
            {
                var services = await classic.GetRfcommServicesForIdAsync(RfcommServiceId.SerialPort, BluetoothCacheMode.Uncached);
                if (services.Services.Count == 0)
                {
                    services = await classic.GetRfcommServicesForIdAsync(RfcommServiceId.FromUuid(NokiaUuids.HandsFree), BluetoothCacheMode.Uncached);
                }

                if (services.Services.Count == 0)
                {
                    return;
                }

                var socket = new StreamSocket();
                await socket.ConnectAsync(services.Services[0].ConnectionHostName, services.Services[0].ConnectionServiceName);
                _classicSockets[normalized] = socket;
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtBluetoothConnectionController.OpenClassicSocket", exception);
            }
        }

        private static ulong ParseAddress(string bluetoothAddress)
        {
            var hex = ConnectedDevice.NormalizeAddress(bluetoothAddress).Replace(":", string.Empty);
            return Convert.ToUInt64(hex, 16);
        }
    }
}
