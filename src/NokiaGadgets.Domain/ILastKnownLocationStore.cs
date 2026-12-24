namespace NokiaGadgets.Domain;

public interface ILastKnownLocationStore
{
    Task InitializeAsync();

    Task SaveAsync(LastKnownLocation location);

    Task<LastKnownLocation?> LoadAsync(string bluetoothAddress);

    Task<IReadOnlyDictionary<string, LastKnownLocation>> LoadAllAsync();
}
