using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class TreasureTagReminderStoreTests : IDisposable
{
    private readonly string _databasePath;

    public TreasureTagReminderStoreTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-tag-icon-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Selected_reminder_icon_survives_reload()
    {
        var store = new SqliteTreasureTagReminderStore(_databasePath);
        await store.SaveAsync(new TreasureTagReminderSelection(
            "AA:AA:AA:AA:AA:01",
            TreasureTagReminderIconKind.Keys,
            customImageBytes: null));

        var reloaded = new SqliteTreasureTagReminderStore(_databasePath);
        var loaded = await reloaded.LoadAsync("aaaaaaaaaa01");

        Assert.NotNull(loaded);
        Assert.Equal("AA:AA:AA:AA:AA:01", loaded!.BluetoothAddress);
        Assert.Equal(TreasureTagReminderIconKind.Keys, loaded.Kind);
        Assert.Null(loaded.CustomImageBytes);
    }

    [Fact]
    public async Task Custom_upload_bytes_are_stored_with_the_custom_icon_kind()
    {
        var store = new SqliteTreasureTagReminderStore(_databasePath);
        var bytes = new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 };

        await store.SaveAsync(new TreasureTagReminderSelection(
            "AA:AA:AA:AA:AA:02",
            TreasureTagReminderIconKind.Custom,
            bytes));

        var loaded = await new SqliteTreasureTagReminderStore(_databasePath).LoadAsync("AA:AA:AA:AA:AA:02");

        Assert.NotNull(loaded);
        Assert.Equal(TreasureTagReminderIconKind.Custom, loaded!.Kind);
        Assert.Equal(bytes, loaded.CustomImageBytes);
    }

    [Fact]
    public async Task Load_all_returns_every_saved_reminder_selection()
    {
        var store = new SqliteTreasureTagReminderStore(_databasePath);
        await store.SaveAsync(new TreasureTagReminderSelection(
            "AA:AA:AA:AA:AA:01",
            TreasureTagReminderIconKind.Keys,
            customImageBytes: null));
        await store.SaveAsync(new TreasureTagReminderSelection(
            "AA:AA:AA:AA:AA:02",
            TreasureTagReminderIconKind.Heart,
            customImageBytes: null));

        var loaded = await store.LoadAllAsync();

        Assert.Equal(2, loaded.Count);
        Assert.Contains(loaded, item => item.BluetoothAddress == "AA:AA:AA:AA:AA:01" && item.Kind == TreasureTagReminderIconKind.Keys);
        Assert.Contains(loaded, item => item.BluetoothAddress == "AA:AA:AA:AA:AA:02" && item.Kind == TreasureTagReminderIconKind.Heart);
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
        catch (IOException)
        {
        }
    }
}
