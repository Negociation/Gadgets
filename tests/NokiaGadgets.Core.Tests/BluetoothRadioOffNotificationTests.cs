using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class BluetoothRadioOffNotificationTests
{
    private const string Bh121Address = "F0:65:DD:8F:EE:F5";
    private const string TagAddress = "90:59:AF:15:11:BF";

    [Fact]
    public void Turning_bluetooth_off_does_not_raise_a_disconnect_toast_for_each_accessory()
    {
        var toasts = new RecordingToastSink();
        var service = CreateService(toasts, radioOn: false);

        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 80)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false)
        });

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void Turning_bluetooth_off_does_not_raise_the_left_behind_alert()
    {
        var toasts = new RecordingToastSink();
        var alerts = new TreasureTagAlertCoordinator(
            new DelegateNotificationSettings((_, optionId, fallback) =>
                optionId == TreasureTagAlertPolicy.LinkLossOptionId ? "1" : fallback),
            toasts);
        var service = new AccessoryNotificationService(
            new MemorySnapshotStore(),
            new DelegateNotificationSettings(ShowAllNotifications),
            toasts,
            alerts,
            radio: new FixedRadio(false));

        service.Observe(new[]
        {
            ConnectedDevice.Create(TagAddress, "Nokia Treasure Tag", isConnected: true, batteryPercent: 100)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(TagAddress, "Nokia Treasure Tag", isConnected: false)
        });

        Assert.Empty(toasts.Items);
    }

    [Fact]
    public void After_a_radio_off_disconnect_the_snapshot_stays_disconnected()
    {
        var toasts = new RecordingToastSink();
        var store = new MemorySnapshotStore();
        var radio = new MutableRadio(isOn: false);
        var service = new AccessoryNotificationService(
            store,
            new DelegateNotificationSettings(ShowAllNotifications),
            toasts,
            radio: radio);

        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 80)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false)
        });

        radio.IsOn = true;
        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false)
        });

        Assert.Empty(toasts.Items);
        Assert.False(store.Load().Devices[Bh121Address].IsConnected);
    }

    [Fact]
    public void A_real_disconnect_still_notifies_while_bluetooth_stays_on()
    {
        var toasts = new RecordingToastSink();
        var service = CreateService(toasts, radioOn: true);

        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: true, batteryPercent: 80)
        });
        service.Observe(new[]
        {
            ConnectedDevice.Create(Bh121Address, "Nokia BH-121", isConnected: false)
        });

        Assert.Equal("Nokia BH-121 desconectado.", Assert.Single(toasts.Items).Body);
    }

    private static AccessoryNotificationService CreateService(RecordingToastSink toasts, bool radioOn)
    {
        return new AccessoryNotificationService(
            new MemorySnapshotStore(),
            new DelegateNotificationSettings(ShowAllNotifications),
            toasts,
            radio: new FixedRadio(radioOn));
    }

    private static string ShowAllNotifications(string address, string optionId, string fallback)
    {
        return DeviceNotificationCatalog.ShowNotificationChoice;
    }

    private sealed class FixedRadio : IBluetoothRadioState
    {
        public FixedRadio(bool isOn)
        {
            IsOn = isOn;
        }

        public bool IsOn { get; }
    }

    private sealed class MutableRadio : IBluetoothRadioState
    {
        public MutableRadio(bool isOn)
        {
            IsOn = isOn;
        }

        public bool IsOn { get; set; }
    }

    private sealed class MemorySnapshotStore : IAccessorySnapshotStore
    {
        private AccessoryMonitorState _state = AccessoryMonitorState.Empty;

        public AccessoryMonitorState Load() => _state;

        public void Save(AccessoryMonitorState state) => _state = state;
    }

    private sealed class DelegateNotificationSettings : IDeviceNotificationSettings
    {
        private readonly Func<string, string, string, string> _read;

        public DelegateNotificationSettings(Func<string, string, string, string> read) => _read = read;

        public string Read(string bluetoothAddress, string optionId, string fallback) =>
            _read(bluetoothAddress, optionId, fallback);

        public void Save(string bluetoothAddress, string optionId, string value)
        {
        }
    }

    private sealed class RecordingToastSink : IAccessoryToastSink
    {
        public List<RecordedToast> Items { get; } = new();

        public void Show(
            string title,
            string body,
            string iconUri,
            string launchArguments,
            bool silent = false,
            string? audioUri = null)
        {
            Items.Add(new RecordedToast(body));
        }
    }

    private sealed record RecordedToast(string Body);
}
