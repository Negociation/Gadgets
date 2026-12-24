using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class NotificationExclusionHistoryStoreTests : IDisposable
{
    private readonly string _databasePath;

    public NotificationExclusionHistoryStoreTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-exclusions-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public async Task Records_the_last_blink_block_date_and_keeps_it_after_reload()
    {
        var store = new SqliteNotificationExclusionHistoryStore(_databasePath);
        var blockedAt = new DateTime(2026, 12, 21, 18, 30, 0, DateTimeKind.Utc);

        await store.RecordBlinkBlockedAsync("Anysphere.Cursor", blockedAt);
        var loaded = await store.LoadAsync("Anysphere.Cursor");

        Assert.Equal("Anysphere.Cursor", loaded.AppId);
        Assert.Equal(blockedAt, loaded.LastBlinkBlockedAtUtc);
        Assert.Equal(0, loaded.IgnoredCount);
    }

    [Fact]
    public async Task Ignored_notifications_accumulate_without_clearing_the_block_date()
    {
        var store = new SqliteNotificationExclusionHistoryStore(_databasePath);
        var blockedAt = new DateTime(2026, 12, 21, 18, 30, 0, DateTimeKind.Utc);
        await store.RecordBlinkBlockedAsync("Anysphere.Cursor", blockedAt);

        await store.IncrementIgnoredAsync("Anysphere.Cursor");
        await store.IncrementIgnoredAsync("Anysphere.Cursor");
        var loaded = await store.LoadAsync("Anysphere.Cursor");

        Assert.Equal(2, loaded.IgnoredCount);
        Assert.Equal(blockedAt, loaded.LastBlinkBlockedAtUtc);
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
