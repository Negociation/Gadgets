namespace NokiaGadgets.Uwp.Services
{
    public interface IDeviceOptionSettings
    {
        string Read(string bluetoothAddress, string optionId, string fallback);

        void Save(string bluetoothAddress, string optionId, string value);
    }

    public interface IDeviceOptionSettingsBatch
    {
        System.Collections.Generic.IReadOnlyDictionary<string, string> ReadMany(
            System.Collections.Generic.IEnumerable<string> bluetoothAddresses,
            string optionId,
            string fallback);
    }
}
