namespace NokiaGadgets.Uwp.Services
{
    public interface IDeviceOptionSettings
    {
        string Read(string bluetoothAddress, string optionId, string fallback);

        void Save(string bluetoothAddress, string optionId, string value);
    }
}
