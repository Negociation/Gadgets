using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using Windows.ApplicationModel.Background;
using Windows.Devices.Bluetooth;
using Windows.Devices.Bluetooth.GenericAttributeProfile;
using Windows.Foundation.Metadata;
using Windows.Storage;
using Windows.Storage.Streams;

namespace NokiaGadgets.Uwp.Runtime.Services
{
    public static class WinRtTreasureTagBackground
    {
        private static readonly object Gate = new object();
        private static TreasureTagBackgroundSynchronizer _synchronizer;
        private static int _synchronizationPending;
        private static Windows.UI.Core.CoreDispatcher _foregroundDispatcher;
        private static readonly Dictionary<string, TreasureTagAccess> AccessResults =
            new Dictionary<string, TreasureTagAccess>(StringComparer.OrdinalIgnoreCase);

        public static bool IsForeground
        {
            get
            {
                lock (Gate)
                {
                    return _foregroundDispatcher != null;
                }
            }
        }

        public static void EnterForeground(Windows.UI.Core.CoreDispatcher dispatcher)
        {
            if (dispatcher == null)
            {
                return;
            }

            lock (Gate)
            {
                _foregroundDispatcher = dispatcher;
                foreach (var address in AccessResults
                    .Where(pair => pair.Value == TreasureTagAccess.Denied)
                    .Select(pair => pair.Key)
                    .ToList())
                {
                    AccessResults.Remove(address);
                }
            }

            if (IsEnabled())
            {
                _ = Task.Run(async () =>
                {
                    try
                    {
                        await GetSynchronizer().SynchronizeForegroundAsync().ConfigureAwait(false);
                    }
                    catch (Exception exception)
                    {
                        RuntimeExceptionLog.Write("WinRtTreasureTagBackground.Foreground", exception);
                    }
                });
            }
        }

        public static void LeaveForeground()
        {
            lock (Gate)
            {
                _foregroundDispatcher = null;
            }
        }

        private static string Folder => ApplicationData.Current.LocalFolder.Path;

        public static bool IsEnabled()
        {
            var platform = WinRtMonitoringComposition.SelectCurrent().Context.Platform;
            return platform != MonitoringPlatform.Desktop
                && TreasureTagBackgroundPolicy.IsEnabled(platform, WinRtBackgroundExecutionSettings.IsEnabled())
                && ApiInformation.IsTypePresent("Windows.ApplicationModel.Background.GattCharacteristicNotificationTrigger");
        }

        public static TreasureTagAlertCoordinator CreateAlerts(
            IDeviceNotificationSettings settings,
            IAccessoryToastSink toasts,
            TreasureTagAlertSource source,
            IQuietZoneStore quietZones,
            ICurrentWifiNetwork wifi)
        {
            var platform = WinRtMonitoringComposition.SelectCurrent().Context.Platform;
            ITreasureTagAlertDeduplicator shared = platform == MonitoringPlatform.Desktop
                ? null
                : new FileTreasureTagAlertDeduplicator(Folder, source);
            var alertToasts = new TreasureTagSoundToastSink(
                toasts,
                WinRtTreasureTagAlertSoundPlayer.Shared,
                exception => RuntimeExceptionLog.Write("TreasureTagSoundToastSink", exception));
            return new TreasureTagAlertCoordinator(
                settings,
                alertToasts,
                quietZones: quietZones,
                wifi: wifi,
                sharedAlerts: shared);
        }

        public static void RequestSynchronization()
        {
            if (Interlocked.CompareExchange(ref _synchronizationPending, 1, 0) != 0)
            {
                return;
            }

            _ = Task.Run(async () =>
            {
                try
                {
                    await SynchronizeAsync().ConfigureAwait(false);
                }
                finally
                {
                    Interlocked.Exchange(ref _synchronizationPending, 0);
                }
            });
        }

        public static async Task SynchronizeAsync()
        {
            try
            {
                var platform = WinRtMonitoringComposition.SelectCurrent().Context.Platform;
                if (platform == MonitoringPlatform.Desktop)
                {
                    UnregisterAll();
                    return;
                }

                RemoveDuplicateRegistrations();
                await GetSynchronizer().SynchronizeAsync().ConfigureAwait(false);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("WinRtTreasureTagBackground.Synchronize", exception);
            }
        }

        public static void UnregisterAll()
        {
            lock (Gate)
            {
                foreach (var task in BackgroundTaskRegistration.AllTasks.ToList())
                {
                    if (TreasureTagBackgroundTrigger.IsTreasureTagTask(task.Value.Name))
                    {
                        task.Value.Unregister(true);
                    }
                }
            }
        }

        private static void RemoveDuplicateRegistrations()
        {
            lock (Gate)
            {
                var duplicates = BackgroundTaskRegistration.AllTasks
                    .Select(task => task.Value)
                    .Where(task => TreasureTagBackgroundTrigger.IsTreasureTagTask(task.Name))
                    .GroupBy(task => task.Name, StringComparer.Ordinal)
                    .Where(group => group.Count() > 1);
                foreach (var group in duplicates)
                {
                    foreach (var task in group.OrderBy(task => task.TaskId).Skip(1))
                    {
                        task.Unregister(true);
                    }
                }
            }
        }

        public static void UnregisterDevice(string bluetoothAddress)
        {
            if (!ConnectedDevice.IsBluetoothAddress(bluetoothAddress))
            {
                return;
            }

            var prefix = TreasureTagBackgroundTrigger.DevicePrefix(bluetoothAddress);
            lock (Gate)
            {
                AccessResults.Remove(ConnectedDevice.NormalizeAddress(bluetoothAddress));
                foreach (var task in BackgroundTaskRegistration.AllTasks.ToList())
                {
                    if (task.Value.Name != null && task.Value.Name.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                    {
                        task.Value.Unregister(true);
                    }
                }
            }
        }

        public static async Task HandleAsync(IBackgroundTaskInstance taskInstance)
        {
            var details = taskInstance.TriggerDetails as Windows.Devices.Bluetooth.Background.GattCharacteristicNotificationTriggerDetails;
            if (details == null)
            {
                RuntimeDiagnosticLog.Write("treasure-tag", "background trigger without GATT details task=" + taskInstance.Task.Name);
                return;
            }

            byte[] value = Array.Empty<byte>();
            if (details.Value != null && details.Value.Length > 0)
            {
                value = new[] { DataReader.FromBuffer(details.Value).ReadByte() };
            }

            var settings = new WinRtDeviceNotificationSettings();
            var alerts = CreateAlerts(
                settings,
                new WinRtAccessoryToastSink(),
                TreasureTagAlertSource.Background,
                new WinRtQuietZoneStore(),
                WinRtWifiNetworkService.Shared);
            var handler = new TreasureTagBackgroundAlertHandler(
                alerts,
                Folder,
                IsEnabled,
                LoadDevicesAsync,
                name => new Transport().Unregister(name));
            await handler.HandleAsync(taskInstance.Task.Name, value).ConfigureAwait(false);
        }

        private static TreasureTagBackgroundSynchronizer GetSynchronizer()
        {
            lock (Gate)
            {
                if (_synchronizer == null)
                {
                    _synchronizer = new TreasureTagBackgroundSynchronizer(
                        new Transport(),
                        Folder,
                        IsEnabled,
                        LoadDevicesAsync,
                        new SystemTreasureTagAlertClock(),
                        exception => RuntimeExceptionLog.Write("WinRtTreasureTagBackground.Register", exception));
                }

                return _synchronizer;
            }
        }

        private static async Task<IReadOnlyList<ConnectedDevice>> LoadDevicesAsync()
        {
            var store = WinRtDeviceStoreFactory.Create();
            await store.InitializeAsync().ConfigureAwait(false);
            var devices = await store.LoadAsync().ConfigureAwait(false);
            var hidden = new HashSet<string>(
                (await store.LoadHiddenAddressesAsync().ConfigureAwait(false))
                    .Select(ConnectedDevice.NormalizeAddress),
                StringComparer.OrdinalIgnoreCase);

            var mockPath = Path.Combine(Folder, BluetoothMockDeviceCatalog.FileName);
            IReadOnlyList<ConnectedDevice> mocks = File.Exists(mockPath)
                ? BluetoothMockDeviceCatalog.Parse(File.ReadAllText(mockPath))
                : Array.Empty<ConnectedDevice>();

            return devices
                .Where(device => !hidden.Contains(device.BluetoothAddress)
                    && !BluetoothMockDeviceCatalog.Contains(mocks, device.BluetoothAddress))
                .ToList();
        }

        public static async Task HandleConnectionAsync(IBackgroundTaskInstance taskInstance)
        {
            var name = taskInstance.Task.Name;
            var address = TreasureTagBackgroundTrigger.ParseConnectionAddress(name);
            if (address == null)
            {
                RuntimeDiagnosticLog.Write("treasure-tag", "invalid connection task=" + name);
                return;
            }

            var devices = await LoadDevicesAsync().ConfigureAwait(false);
            var device = TreasureTagBackgroundPolicy.FindDevice(devices, address);
            if (!IsEnabled() || device == null || !TreasureTagBackgroundPolicy.CanListen(Folder, device))
            {
                new Transport().Unregister(name);
                return;
            }

            var numericAddress = Convert.ToUInt64(address.Replace(":", string.Empty), 16);
            using (var lowEnergy = await BluetoothLEDevice.FromBluetoothAddressAsync(numericAddress))
            {
                if (lowEnergy == null)
                {
                    return;
                }

                var connected = lowEnergy.ConnectionStatus == BluetoothConnectionStatus.Connected;
                RuntimeDiagnosticLog.Write("treasure-tag", "connection changed address=" + address + " connected=" + connected);
                if (!connected)
                {
                    return;
                }
            }

            await GetSynchronizer().RestoreAfterConnectionAsync(address).ConfigureAwait(false);
        }

        private sealed class Transport : ITreasureTagConnectionTransport
        {
            public IReadOnlyList<string> GetRegisteredTaskNames()
            {
                return BackgroundTaskRegistration.AllTasks
                    .Select(task => task.Value.Name)
                    .Where(name => name != null)
                    .ToList();
            }

            public void Unregister(string taskName)
            {
                lock (Gate)
                {
                    foreach (var task in BackgroundTaskRegistration.AllTasks.ToList())
                    {
                        if (string.Equals(task.Value.Name, taskName, StringComparison.Ordinal))
                        {
                            task.Value.Unregister(true);
                        }
                    }
                }
            }

            public async Task<ITreasureTagBackgroundConnection> OpenAsync(ConnectedDevice device)
            {
                var hex = ConnectedDevice.NormalizeAddress(device.BluetoothAddress).Replace(":", string.Empty);
                var address = Convert.ToUInt64(hex, 16);
                var lowEnergy = await BluetoothLEDevice.FromBluetoothAddressAsync(address);
                if (lowEnergy == null)
                {
                    return null;
                }

                GattDeviceService service = null;
                try
                {
                    if (lowEnergy.ConnectionStatus != BluetoothConnectionStatus.Connected)
                    {
                        lowEnergy.Dispose();
                        return null;
                    }

                    var services = await lowEnergy.GetGattServicesForUuidAsync(
                        NokiaUuids.NokiaConfig,
                        BluetoothCacheMode.Cached);
                    if (services.Status != GattCommunicationStatus.Success || services.Services.Count == 0)
                    {
                        DisposeServices(services);
                        services = await lowEnergy.GetGattServicesForUuidAsync(
                            NokiaUuids.NokiaConfig,
                            BluetoothCacheMode.Uncached);
                    }

                    if (services.Status == GattCommunicationStatus.Success && services.Services.Count > 0)
                    {
                        service = services.Services[0];
                        for (var index = 1; index < services.Services.Count; index++)
                        {
                            services.Services[index].Dispose();
                        }

                        return new Connection(lowEnergy, service);
                    }

                    DisposeServices(services);
                    lowEnergy.Dispose();
                    return null;
                }
                catch
                {
                    service?.Dispose();
                    lowEnergy.Dispose();
                    throw;
                }
            }
        }

        private static void DisposeServices(GattDeviceServicesResult services)
        {
            if (services == null)
            {
                return;
            }

            foreach (var service in services.Services)
            {
                service.Dispose();
            }
        }

        private sealed class Connection :
            ITreasureTagBackgroundConnection,
            ITreasureTagConnectionRegistration,
            ITreasureTagAccessConnection
        {
            private readonly BluetoothLEDevice _device;
            private readonly GattDeviceService _service;
            private readonly Dictionary<string, GattCharacteristic> _characteristics =
                new Dictionary<string, GattCharacteristic>(StringComparer.Ordinal);
            private bool _keyPressModeWritten;

            public Connection(BluetoothLEDevice device, GattDeviceService service)
            {
                _device = device;
                _service = service;
            }

            private string Address =>
                ConnectedDevice.NormalizeAddress(_device.BluetoothAddress.ToString("X12"));

            public async Task<TreasureTagAccess> RequestAccessAsync()
            {
                var address = Address;
                Windows.UI.Core.CoreDispatcher dispatcher;
                lock (Gate)
                {
                    if (AccessResults.TryGetValue(address, out var previous))
                    {
                        return previous;
                    }

                    dispatcher = _foregroundDispatcher;
                }

                if (dispatcher == null)
                {
                    return TreasureTagAccess.Unavailable;
                }

                try
                {
                    var completion = new TaskCompletionSource<TreasureTagAccess>(
                        TaskCreationOptions.RunContinuationsAsynchronously);
                    await dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Normal, async () =>
                    {
                        try
                        {
                            if (!IsForeground || !IsEnabled())
                            {
                                completion.TrySetResult(TreasureTagAccess.Unavailable);
                                return;
                            }

                            try
                            {
                                var background = await BackgroundExecutionManager.RequestAccessAsync();
                                RuntimeDiagnosticLog.Write("treasure-tag", "background access=" + background);
                            }
                            catch (Exception exception)
                            {
                                RuntimeExceptionLog.Write("WinRtTreasureTagBackground.BackgroundAccess", exception);
                            }

                            completion.TrySetResult(await RequestDeviceAccessAsync(address));
                        }
                        catch (Exception exception)
                        {
                            completion.TrySetException(exception);
                        }
                    });

                    var result = await completion.Task.ConfigureAwait(false);
                    if (result != TreasureTagAccess.Unavailable)
                    {
                        lock (Gate)
                        {
                            AccessResults[address] = result;
                        }
                    }

                    return result;
                }
                catch (Exception exception)
                {
                    RuntimeExceptionLog.Write("WinRtTreasureTagBackground.RequestAccess", exception);
                    return TreasureTagAccess.Unavailable;
                }
            }

            // Called on the UI thread so Windows can display its consent prompt.
            private async Task<TreasureTagAccess> RequestDeviceAccessAsync(string address)
            {
                var deviceAccess = await _device.RequestAccessAsync();
                RuntimeDiagnosticLog.Write(
                    "treasure-tag",
                    "device access address=" + address + " status=" + deviceAccess);
                if (IsDenied(deviceAccess))
                {
                    return TreasureTagAccess.Denied;
                }

                var serviceAccess = await _service.RequestAccessAsync();
                RuntimeDiagnosticLog.Write(
                    "treasure-tag",
                    "service access address=" + address + " status=" + serviceAccess);
                if (IsDenied(serviceAccess))
                {
                    return TreasureTagAccess.Denied;
                }

                return deviceAccess == Windows.Devices.Enumeration.DeviceAccessStatus.Allowed
                    && serviceAccess == Windows.Devices.Enumeration.DeviceAccessStatus.Allowed
                    ? TreasureTagAccess.Allowed
                    : TreasureTagAccess.Unavailable;
            }

            private static bool IsDenied(Windows.Devices.Enumeration.DeviceAccessStatus status)
            {
                return status == Windows.Devices.Enumeration.DeviceAccessStatus.DeniedByUser
                    || status == Windows.Devices.Enumeration.DeviceAccessStatus.DeniedBySystem;
            }

            public async Task<bool> PrepareAsync(TreasureTagBackgroundTrigger trigger)
            {
                if (trigger.Kind == TreasureTagAlertKind.KeyPress && !_keyPressModeWritten)
                {
                    var mode = await FindCharacteristicAsync(NokiaUuids.PreciousApplication).ConfigureAwait(false);
                    if (mode != null)
                    {
                        var writer = new DataWriter();
                        writer.WriteByte(TreasureTagAlertPolicy.KeyPressMode);
                        var modeStatus = await mode.WriteValueAsync(
                            writer.DetachBuffer(),
                            GattWriteOption.WriteWithoutResponse);
                        if (modeStatus != GattCommunicationStatus.Success)
                        {
                            throw new InvalidOperationException("Falha ao ativar o botão da Treasure Tag: " + modeStatus);
                        }

                        _keyPressModeWritten = true;
                    }
                }

                var characteristic = await FindCharacteristicAsync(trigger.CharacteristicUuid).ConfigureAwait(false);
                if (characteristic == null)
                {
                    return false;
                }

                var properties = characteristic.CharacteristicProperties;
                var configuration = !properties.HasFlag(GattCharacteristicProperties.Notify)
                    && properties.HasFlag(GattCharacteristicProperties.Indicate)
                    ? GattClientCharacteristicConfigurationDescriptorValue.Indicate
                    : GattClientCharacteristicConfigurationDescriptorValue.Notify;
                var status = await characteristic.WriteClientCharacteristicConfigurationDescriptorAsync(configuration);
                if (status != GattCommunicationStatus.Success)
                {
                    throw new InvalidOperationException("Falha ao ativar notificações da Treasure Tag: " + status);
                }

                _characteristics[trigger.TaskName] = characteristic;
                return true;
            }

            public void Register(TreasureTagBackgroundTrigger trigger)
            {
                lock (Gate)
                {
                    if (!IsEnabled()
                        || BluetoothManualDisconnectStore.Contains(Folder, trigger.Address)
                        || BluetoothDisconnectHoldStore.Contains(Folder, trigger.Address))
                    {
                        return;
                    }

                    var builder = new BackgroundTaskBuilder
                    {
                        Name = trigger.TaskName,
                        TaskEntryPoint = TreasureTagBackgroundPolicy.TaskEntryPoint
                    };
                    builder.SetTrigger(new GattCharacteristicNotificationTrigger(_characteristics[trigger.TaskName]));
                    builder.Register();
                    RuntimeDiagnosticLog.Write("treasure-tag", "background registered task=" + trigger.TaskName);
                }
            }

            public async Task RegisterConnectionAsync(string taskName)
            {
                if (!ApiInformation.IsTypePresent("Windows.ApplicationModel.Background.DeviceConnectionChangeTrigger"))
                {
                    throw new NotSupportedException("Device connection change trigger is unavailable.");
                }

                var address = TreasureTagBackgroundTrigger.ParseConnectionAddress(taskName);
                if (address == null)
                {
                    throw new ArgumentException("Invalid Treasure Tag connection task.", nameof(taskName));
                }

                var trigger = await DeviceConnectionChangeTrigger.FromIdAsync(_device.DeviceId);
                if (trigger == null)
                {
                    throw new InvalidOperationException("Windows did not create a connection trigger for " + address);
                }

                if (trigger.CanMaintainConnection)
                {
                    trigger.MaintainConnection = true;
                }

                lock (Gate)
                {
                    if (!IsEnabled()
                        || BluetoothManualDisconnectStore.Contains(Folder, address)
                        || BluetoothDisconnectHoldStore.Contains(Folder, address))
                    {
                        return;
                    }

                    if (BackgroundTaskRegistration.AllTasks.Any(task =>
                        string.Equals(task.Value.Name, taskName, StringComparison.Ordinal)))
                    {
                        return;
                    }

                    var builder = new BackgroundTaskBuilder
                    {
                        Name = taskName,
                        TaskEntryPoint = TreasureTagBackgroundTrigger.ConnectionTaskEntryPoint
                    };
                    builder.SetTrigger(trigger);
                    builder.Register();
                    RuntimeDiagnosticLog.Write("treasure-tag", "background registered task=" + taskName);
                }
            }

            public void UnregisterConnection(string taskName)
            {
                new Transport().Unregister(taskName);
            }

            public void Dispose()
            {
                _characteristics.Clear();
                _service.Dispose();
                _device.Dispose();
            }

            private async Task<GattCharacteristic> FindCharacteristicAsync(Guid uuid)
            {
                var result = await _service.GetCharacteristicsForUuidAsync(uuid, BluetoothCacheMode.Cached);
                if (result.Status != GattCommunicationStatus.Success || result.Characteristics.Count == 0)
                {
                    result = await _service.GetCharacteristicsForUuidAsync(uuid, BluetoothCacheMode.Uncached);
                }

                return result.Status == GattCommunicationStatus.Success && result.Characteristics.Count > 0
                    ? result.Characteristics[0]
                    : null;
            }
        }
    }
}
