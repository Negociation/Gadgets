namespace NokiaGadgets.Domain;

public interface IDeviceStore
{
    Task InitializeAsync();

    Task SaveAsync(IReadOnlyList<ConnectedDevice> devices);

    Task UpdateAsync(ConnectedDevice device);

    Task<IReadOnlyList<ConnectedDevice>> LoadAsync();

    Task<IReadOnlyDictionary<string, DateTime>> LoadUpdatedAtUtcAsync();

    Task HideAsync(string bluetoothAddress);

    Task<IReadOnlyList<string>> LoadHiddenAddressesAsync();

    Task SetPinnedAsync(string bluetoothAddress, bool isPinned);

    Task<bool> IsPinnedAsync(string bluetoothAddress);

    Task<IReadOnlyList<string>> LoadPinnedAddressesAsync();

    Task SetOobeCompletedAsync(string bluetoothAddress, bool completed);

    Task<bool> IsOobeCompletedAsync(string bluetoothAddress);

    Task SaveNfcAccessoryAsync(NfcAccessory accessory);

    Task<IReadOnlyList<NfcAccessory>> LoadNfcAccessoriesAsync();
}
