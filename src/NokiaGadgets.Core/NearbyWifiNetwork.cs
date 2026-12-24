namespace NokiaGadgets.Core;

public sealed class NearbyWifiNetwork
{
    public NearbyWifiNetwork(string ssid, int signalBars, bool isConnected)
    {
        Ssid = ssid ?? string.Empty;
        SignalBars = signalBars < 0 ? 0 : signalBars > 4 ? 4 : signalBars;
        IsConnected = isConnected;
    }

    public string Ssid { get; }

    public int SignalBars { get; }

    public bool IsConnected { get; }
}
