namespace NokiaGadgets.Domain;

public interface ITreasureTagReminderStore
{
    Task InitializeAsync();

    Task SaveAsync(TreasureTagReminderSelection selection);

    Task<TreasureTagReminderSelection?> LoadAsync(string bluetoothAddress);

    Task<IReadOnlyList<TreasureTagReminderSelection>> LoadAllAsync();
}
