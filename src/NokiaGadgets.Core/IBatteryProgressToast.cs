namespace NokiaGadgets.Core;

// One low-battery progress bar per device, kept in the notification center.
public interface IBatteryProgressToast
{
    // Pops the banner, replacing any bar already shown for the device.
    void Show(string bluetoothAddress, string title, int percent, string iconUri, string launchArguments);

    // Changes the level without popping; does nothing when the user dismissed the bar.
    void Update(string bluetoothAddress, int percent);

    void Remove(string bluetoothAddress);
}
