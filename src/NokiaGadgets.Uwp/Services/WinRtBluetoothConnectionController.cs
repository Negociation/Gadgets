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
            var useOemRadio = DeviceHubRadioProxy.UsesOemRadioController(DevicePlatform.IsDesktop);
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
                    var session = await GattSession.FromDeviceIdAsync(ble.BluetoothDeviceId);
                    if (session != null)
                    {
                        session.MaintainConnection = true;
                    }
                }

                if (useOemRadio)
                {
                    WinRtBtRadioController.Connect(normalized);
                    await Task.Delay(TimeSpan.FromMilliseconds(1200)).ConfigureAwait(true);
                }
                else if (classic != null)
                {
                    try
                    {
                        await WinRtBluetoothRadioBridge.ApplyAsync(BluetoothRadioAction.Connect, normalized).ConfigureAwait(true);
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
            }
        }

        public async Task DisconnectAsync(string bluetoothAddress)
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
            var bleConnected = false;
            var classicConnected = false;
            var ble = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
            var classic = await BluetoothDevice.FromBluetoothAddressAsync(address);
            try
            {
                bleConnected = ble != null && ble.ConnectionStatus == BluetoothConnectionStatus.Connected;
                classicConnected = classic != null && classic.ConnectionStatus == BluetoothConnectionStatus.Connected;
                if (ble == null && classic == null)
                {
                    throw new InvalidOperationException("Aparelho Bluetooth não encontrado.");
                }

                var plan = BluetoothDisconnectPlan.For(bleConnected, classicConnected);
                if (!plan.DisconnectBle && !plan.DisconnectClassic)
                {
                    return;
                }

                try
                {
                    var useOemRadio = DeviceHubRadioProxy.UsesOemRadioController(DevicePlatform.IsDesktop);
                    if (plan.DisconnectBle)
                    {
                        BluetoothDisconnectHoldStore.Add(folder, normalized);
                        WinRtGattAccessoryClient.Release(normalized);
                        if (ble != null)
                        {
                            var session = await GattSession.FromDeviceIdAsync(ble.BluetoothDeviceId);
                            if (session != null)
                            {
                                session.MaintainConnection = false;
                                session.Dispose();
                            }
                        }

                        if (useOemRadio)
                        {
                            WinRtBtRadioController.Disconnect(normalized);
                        }
                        else
                        {
                            await WinRtBluetoothRadioBridge.ApplyAsync(BluetoothRadioAction.ReleaseBle, normalized).ConfigureAwait(true);
                        }
                    }

                    if (plan.DisconnectClassic)
                    {
                        if (useOemRadio)
                        {
                            if (!plan.DisconnectBle)
                            {
                                WinRtBtRadioController.Disconnect(normalized);
                            }
                        }
                        else
                        {
                            await WinRtBluetoothRadioBridge.ApplyAsync(BluetoothRadioAction.Disconnect, normalized).ConfigureAwait(true);
                        }
                    }
                }
                catch
                {
                    BluetoothDisconnectHoldStore.Remove(folder, normalized);
                    throw;
                }
            }
            finally
            {
                ble?.Dispose();
                classic?.Dispose();
            }

            if (!await WaitUntilDisconnectedAsync(address).ConfigureAwait(true))
            {
                BluetoothDisconnectHoldStore.Remove(folder, normalized);
                throw new InvalidOperationException("O acessório continua conectado.");
            }

            BluetoothDisconnectHoldStore.Remove(folder, normalized);
            BluetoothManualDisconnectStore.Add(folder, normalized);
        }

        private static async Task<bool> WaitUntilDisconnectedAsync(ulong address)
        {
            for (var attempt = 0; attempt < 20; attempt++)
            {
                var ble = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
                var classic = await BluetoothDevice.FromBluetoothAddressAsync(address);
                try
                {
                    var bleConnected = ble != null && ble.ConnectionStatus == BluetoothConnectionStatus.Connected;
                    var classicConnected = classic != null && classic.ConnectionStatus == BluetoothConnectionStatus.Connected;
                    if (BluetoothDisconnectListenPolicy.IsDisconnected(bleConnected, classicConnected))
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
