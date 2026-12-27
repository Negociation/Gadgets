namespace NokiaGadgets.Core.Tests;

public sealed class DeletedDeviceDataCleanerTests : IDisposable
{
    private const string Address = "60:F4:3A:B4:9A:6F";
    private const string Other = "F0:65:DD:8F:EE:F5";
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "ng-clean-" + Guid.NewGuid().ToString("N"));

    public DeletedDeviceDataCleanerTests()
    {
        Directory.CreateDirectory(_folder);
    }

    [Fact]
    public void Clears_only_the_deleted_devices_preferences_and_snapshots()
    {
        var settings = new Dictionary<string, object>
        {
            [DeviceNotificationSettingsKey.For(Address, "accessory-name")] = "Meu fone",
            [DeviceNotificationSettingsKey.For(Other, "accessory-name")] = "Outro",
            [AccessoryMonitorSchedule.SnapshotSettingsKey] = AccessoryMonitorStateCodec.Encode(
                new AccessoryMonitorState(true, new Dictionary<string, AccessoryDeviceSnapshot>
                {
                    [Address] = new(true, 80),
                    [Other] = new(true, 50)
                }))
        };
        var notifications = Path.Combine(_folder, LocalSettingsConstants.NotificationSettingsFileName);
        File.WriteAllText(notifications, DeviceNotificationSettingsCodec.Encode(new Dictionary<string, string>
        {
            [DeviceNotificationSettingsKey.For(Address, "connect")] = "1",
            [DeviceNotificationSettingsKey.For(Other, "connect")] = "1"
        }));
        var quiet = Path.Combine(_folder, LocalSettingsConstants.QuietZonesFileName);
        File.WriteAllText(quiet, Address + "\tCasa\n" + Other + "\tCasa");
        BluetoothDisconnectHoldStore.Add(_folder, Address);
        Directory.CreateDirectory(Path.Combine(_folder, "TreasureTagIcons"));
        File.WriteAllText(Path.Combine(_folder, TreasureTagComposedIcon.CustomRelativePath(Address)), "icon");
        File.WriteAllText(Path.Combine(_folder, TreasureTagComposedIcon.CustomRelativePath(Other)), "icon");

        new DeletedDeviceDataCleaner(_folder, () => settings).Clear(Address);

        Assert.False(settings.ContainsKey(DeviceNotificationSettingsKey.For(Address, "accessory-name")));
        Assert.True(settings.ContainsKey(DeviceNotificationSettingsKey.For(Other, "accessory-name")));
        var snapshot = AccessoryMonitorStateCodec.Decode((string)settings[AccessoryMonitorSchedule.SnapshotSettingsKey]);
        Assert.True(snapshot.HasBaseline);
        Assert.Equal(Other, Assert.Single(snapshot.Devices).Key);
        Assert.DoesNotContain(Address, File.ReadAllText(notifications));
        Assert.Contains(Other, File.ReadAllText(notifications));
        Assert.DoesNotContain(Address, File.ReadAllText(quiet));
        Assert.Contains(Other, File.ReadAllText(quiet));
        Assert.False(BluetoothDisconnectHoldStore.Contains(_folder, Address));
        Assert.False(File.Exists(Path.Combine(_folder, TreasureTagComposedIcon.CustomRelativePath(Address))));
        Assert.True(File.Exists(Path.Combine(_folder, TreasureTagComposedIcon.CustomRelativePath(Other))));
    }

    [Fact]
    public void Defers_settings_cleanup_when_the_process_cannot_access_them()
    {
        var settings = new Dictionary<string, object>
        {
            [DeviceNotificationSettingsKey.For(Address, "accessory-name")] = "Meu fone"
        };

        new DeletedDeviceDataCleaner(_folder, () => null).Clear(Address);
        Assert.Single(settings);

        new DeletedDeviceDataCleaner(_folder, () => settings).ClearPendingSettings();
        Assert.Empty(settings);
    }

    public void Dispose()
    {
        Directory.Delete(_folder, true);
    }
}
