namespace NokiaGadgets.Core;

public static class BluetoothRadioOffPolicy
{
    public static bool SuppressesDisconnectAlerts(bool radioIsOn)
    {
        return !radioIsOn;
    }

    public static bool InterceptsConnect(bool radioIsOn)
    {
        return !radioIsOn;
    }
}
