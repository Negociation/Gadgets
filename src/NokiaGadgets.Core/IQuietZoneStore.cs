namespace NokiaGadgets.Core;

public interface IQuietZoneStore
{
    IReadOnlyList<string> Load(string bluetoothAddress);

    void Save(string bluetoothAddress, IEnumerable<string> ssids);
}
