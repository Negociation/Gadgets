using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryNotificationConcurrencyTests : IDisposable
{
    private const string Address = "F0:65:DD:8F:EE:F5";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-notify-" + Guid.NewGuid().ToString("N"));

    public AccessoryNotificationConcurrencyTests()
    {
        Directory.CreateDirectory(_folder);
    }

    [Fact]
    public async Task Concurrent_observations_emit_one_disconnect_and_save_before_showing_it()
    {
        var store = new Store();
        var toasts = new Toasts(store);
        Create(store, toasts).Observe(new[] { Device(true) });

        var tasks = Enumerable.Range(0, 8).Select(index => Task.Run(() =>
        {
            var service = Create(store, toasts);
            if (index % 2 == 0)
            {
                service.Observe(new[] { Device(false) });
            }
            else
            {
                service.ObserveChange(Device(false));
            }
        }));
        await Task.WhenAll(tasks);

        Assert.Equal(new[] { "Nokia BH-121 desconectado." }, toasts.Bodies);
        Assert.True(toasts.SavedBeforeShowing);

        Create(store, toasts).ObserveChange(Device(true));
        Create(store, toasts).ObserveChange(Device(false));
        Assert.Equal(
            new[] { "Nokia BH-121 desconectado.", "Nokia BH-121 conectado.", "Nokia BH-121 desconectado." },
            toasts.Bodies);
    }

    [Fact]
    public async Task Lock_excludes_other_flows()
    {
        var path = Path.Combine(_folder, "notification.lock");
        var first = new FileAccessoryNotificationLock(path);
        var second = new FileAccessoryNotificationLock(path);

        Task<bool> waiting;
        using (await first.AcquireAsync())
        {
            waiting = Task.Run(async () =>
            {
                using (await second.AcquireAsync())
                {
                    return true;
                }
            });
            var completed = await Task.WhenAny(waiting, Task.Delay(150));
            Assert.NotSame(waiting, completed);
        }

        Assert.True(await waiting);
    }

    private AccessoryNotificationService Create(Store store, Toasts toasts)
    {
        return new AccessoryNotificationService(
            store,
            new Settings(),
            toasts,
            notificationLock: new FileAccessoryNotificationLock(Path.Combine(_folder, "notification.lock")));
    }

    private static ConnectedDevice Device(bool connected) =>
        ConnectedDevice.Create(Address, "Nokia BH-121", connected);

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, true);
        }
        catch (IOException)
        {
        }
    }

    private sealed class Store : IAccessorySnapshotStore
    {
        private AccessoryMonitorState _state = AccessoryMonitorState.Empty;

        public AccessoryMonitorState Load()
        {
            var state = _state;
            Thread.Sleep(10);
            return state;
        }

        public void Save(AccessoryMonitorState state) => _state = state;
    }

    private sealed class Settings : IDeviceNotificationSettings
    {
        public string Read(string bluetoothAddress, string optionId, string fallback) =>
            optionId == DeviceNotificationCatalog.ConnectOptionId
                ? DeviceNotificationCatalog.ShowNotificationChoice
                : fallback;

        public void Save(string bluetoothAddress, string optionId, string value)
        {
        }
    }

    private sealed class Toasts : IAccessoryToastSink
    {
        private readonly Store _store;

        public Toasts(Store store) => _store = store;

        public List<string> Bodies { get; } = new();
        public bool SavedBeforeShowing { get; private set; } = true;

        public void Show(string title, string body, string iconUri, string launchArguments, bool silent = false, string? audioUri = null)
        {
            lock (Bodies)
            {
                Bodies.Add(body);
                var connected = body.EndsWith(" conectado.", StringComparison.Ordinal);
                if (_store.Load().Devices[Address].IsConnected != connected)
                {
                    SavedBeforeShowing = false;
                }
            }
        }
    }
}
