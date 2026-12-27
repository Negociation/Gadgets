using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceRemovalTests : IDisposable
{
    private const string Address = "60:F4:3A:B4:9A:6F";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-remove-" + Guid.NewGuid().ToString("N"));
    private readonly Scanner _scanner = new();
    private readonly DeviceCatalogService _catalog;

    public DeviceRemovalTests()
    {
        Batteries_V2.Init();
        Directory.CreateDirectory(_folder);
        _catalog = new DeviceCatalogService(_scanner, new SqliteDeviceStore(Path.Combine(_folder, "devices.db"), _ => { }));
    }

    [Fact]
    public async Task Removing_a_bluetooth_device_deletes_it_before_closing_its_connection()
    {
        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();
        var disconnected = new List<string>();

        var error = await DeviceRemoval.RemoveAsync(_catalog, Address, async address =>
        {
            Assert.True(await _catalog.IsHiddenAsync(address));
            disconnected.Add(address);
        });

        Assert.Null(error);
        Assert.Equal(new[] { Address }, disconnected);
        Assert.True(await _catalog.IsHiddenAsync(Address));

        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", false) };
        await _catalog.RefreshAsync();
        Assert.True(await _catalog.IsHiddenAsync(Address));

        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();
        Assert.False(await _catalog.IsHiddenAsync(Address));
    }

    [Fact]
    public async Task Failed_disconnection_keeps_the_device_removed_and_reports_the_error()
    {
        _scanner.Devices = new[] { ConnectedDevice.Create(Address, "EDIFIER W820BT", true) };
        await _catalog.RefreshAsync();
        var failure = new InvalidOperationException("still connected");

        var error = await DeviceRemoval.RemoveAsync(_catalog, Address, _ => throw failure);

        Assert.Same(failure, error);
        await _catalog.RefreshAsync();
        Assert.True(await _catalog.IsHiddenAsync(Address));
    }

    [Theory]
    [InlineData("NFC:1234")]
    [InlineData("AUDIO:35524175C48927FF")]
    public async Task Removing_non_bluetooth_devices_does_not_disconnect_bluetooth(string address)
    {
        var called = false;

        var error = await DeviceRemoval.RemoveAsync(_catalog, address, _ =>
        {
            called = true;
            return Task.CompletedTask;
        });

        Assert.Null(error);
        Assert.False(called);
        Assert.True(await _catalog.IsHiddenAsync(address));
    }

    public void Dispose()
    {
        try
        {
            Directory.Delete(_folder, true);
        }
        catch (IOException)
        {
        }
        catch (UnauthorizedAccessException)
        {
        }
    }

    private sealed class Scanner : IBluetoothScanner
    {
        public IReadOnlyList<ConnectedDevice> Devices { get; set; } = Array.Empty<ConnectedDevice>();

        public Task<IReadOnlyList<ConnectedDevice>> GetConnectedDevicesAsync() => Task.FromResult(Devices);
    }
}
