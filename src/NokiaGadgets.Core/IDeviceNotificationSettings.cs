namespace NokiaGadgets.Core;

public interface IDeviceNotificationSettings
{
    string Read(string bluetoothAddress, string optionId, string fallback);

    void Save(string bluetoothAddress, string optionId, string value);
}
