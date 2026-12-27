using System.Collections.ObjectModel;
using System.Collections.Specialized;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class ResponsiveListingTests : IDisposable
{
    private readonly string _databasePath;

    public ResponsiveListingTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-responsive-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public void Reconcile_keeps_existing_items_and_applies_only_differences()
    {
        var first = new Item("A", "old");
        var second = new Item("B", "same");
        var removed = new Item("C", "removed");
        var current = new ObservableCollection<Item> { first, second, removed };
        var actions = new List<NotifyCollectionChangedAction>();
        current.CollectionChanged += (_, e) => actions.Add(e.Action);
        var added = new Item("D", "new");

        ListingCollectionReconciler.Reconcile(
            current,
            new[] { new Item("b", "same"), new Item("A", "changed"), added },
            item => item.Key,
            (existing, incoming) => existing.Value = incoming.Value);

        Assert.Same(second, current[0]);
        Assert.Same(first, current[1]);
        Assert.Same(added, current[2]);
        Assert.Equal("changed", first.Value);
        Assert.Equal(3, current.Count);
        Assert.DoesNotContain(NotifyCollectionChangedAction.Reset, actions);

        actions.Clear();
        ListingCollectionReconciler.Reconcile(
            current,
            new[] { new Item("B", "same"), new Item("A", "changed"), new Item("D", "new") },
            item => item.Key,
            (existing, incoming) => existing.Value = incoming.Value);
        Assert.Empty(actions);
    }

    [Fact]
    public async Task Refresh_reports_discovered_devices_before_battery_reads_finish()
    {
        var store = new SqliteDeviceStore(_databasePath);
        var scanner = new ProgressiveScanner();
        var catalog = new DeviceCatalogService(scanner, store);
        scanner.Discovery = new[]
        {
            ConnectedDevice.Create("60:F4:3A:B4:9A:6F", "EDIFIER W820BT", true, 70),
            ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", true, 50)
        };
        scanner.Final = scanner.Discovery;
        await catalog.RefreshAsync();
        await catalog.HideAsync("90:59:AF:15:11:BF");

        scanner.Discovery = new[]
        {
            ConnectedDevice.Create("60:F4:3A:B4:9A:6F", "EDIFIER W820BT", true),
            ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", true),
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", false, 20)
        };
        scanner.Final = new[]
        {
            ConnectedDevice.Create("60:F4:3A:B4:9A:6F", "EDIFIER W820BT", true, 0),
            ConnectedDevice.Create("90:59:AF:15:11:BF", "Nokia Treasure Tag", true),
            ConnectedDevice.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", false)
        };
        scanner.BatteryGate = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var discovered = new TaskCompletionSource<IReadOnlyList<DeviceTile>>(TaskCreationOptions.RunContinuationsAsynchronously);

        var refresh = catalog.RefreshAsync(tiles =>
        {
            discovered.TrySetResult(tiles);
            return Task.CompletedTask;
        });
        var completed = await Task.WhenAny(discovered.Task, Task.Delay(TimeSpan.FromSeconds(10)));
        Assert.Same(discovered.Task, completed);
        var intermediate = await discovered.Task;

        Assert.False(refresh.IsCompleted);
        Assert.Equal(2, intermediate.Count);
        Assert.Equal(70, intermediate.Single(tile => tile.BluetoothAddress == "60:F4:3A:B4:9A:6F").BatteryPercent);
        Assert.Null(intermediate.Single(tile => tile.BluetoothAddress == "F0:65:DD:8F:EE:F5").BatteryPercent);

        scanner.BatteryGate.SetResult(true);
        var final = await refresh;
        Assert.Equal(0, final.Single(tile => tile.BluetoothAddress == "60:F4:3A:B4:9A:6F").BatteryPercent);
    }

    [Fact]
    public async Task Concurrent_scans_share_one_running_scan()
    {
        var coordinator = new SharedScanCoordinator();
        var gate = new TaskCompletionSource<IReadOnlyList<ConnectedDevice>>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        Func<Task<IReadOnlyList<ConnectedDevice>>> scan = () =>
        {
            Interlocked.Increment(ref calls);
            return gate.Task;
        };

        var first = coordinator.RunAsync("mobile", scan);
        var second = coordinator.RunAsync("mobile", scan);
        gate.SetResult(Array.Empty<ConnectedDevice>());
        await Task.WhenAll(first, second);

        Assert.Equal(1, calls);
        await coordinator.RunAsync("mobile", scan);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void Listing_loads_saved_devices_before_checking_bluetooth()
    {
        var root = FindRoot();
        var code = File.ReadAllText(Path.Combine(root, "src", "NokiaGadgets.Uwp", "ViewModels", "DevicesViewModel.cs"));
        var start = code.IndexOf("private async Task RefreshOnceAsync()", StringComparison.Ordinal);
        var end = code.IndexOf("private async Task ApplyListingTilesAsync", start, StringComparison.Ordinal);
        var refresh = code.Substring(start, end - start);

        var saved = refresh.IndexOf("_catalog.LoadListingAsync()", StringComparison.Ordinal);
        var radio = refresh.IndexOf("WinRtBluetoothRadioMonitor.Shared.RefreshNowAsync()", StringComparison.Ordinal);
        Assert.True(saved >= 0 && radio > saved);
        Assert.Contains("Task.Run", refresh);
        Assert.DoesNotContain("Tiles.Clear()", code);
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory != null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException();
    }

    public void Dispose()
    {
        try
        {
            File.Delete(_databasePath);
        }
        catch (IOException)
        {
        }
    }

    private sealed class Item
    {
        public Item(string key, string value)
        {
            Key = key;
            Value = value;
        }

        public string Key { get; }
        public string Value { get; set; }
    }

    private sealed class ProgressiveScanner : IProgressiveBluetoothScanner
    {
        public IReadOnlyList<ConnectedDevice> Discovery { get; set; } = Array.Empty<ConnectedDevice>();
        public IReadOnlyList<ConnectedDevice> Final { get; set; } = Array.Empty<ConnectedDevice>();
        public TaskCompletionSource<bool>? BatteryGate { get; set; }

        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync() => ScanAsync(null);

        public async Task<IReadOnlyList<ConnectedDevice>> ScanAsync(
            Func<IReadOnlyList<ConnectedDevice>, Task>? discovered)
        {
            if (discovered != null)
            {
                await discovered(Discovery);
            }

            if (BatteryGate != null)
            {
                await BatteryGate.Task;
            }

            return Final;
        }
    }
}
