namespace NokiaGadgets.Domain;

public interface INotificationExclusionHistoryStore
{
    Task InitializeAsync();

    Task RecordBlinkBlockedAsync(string appId, DateTime blockedAtUtc);

    Task IncrementIgnoredAsync(string appId);

    Task<NotificationExclusionHistory> LoadAsync(string appId);

    Task<IReadOnlyDictionary<string, NotificationExclusionHistory>> LoadAllAsync();
}
