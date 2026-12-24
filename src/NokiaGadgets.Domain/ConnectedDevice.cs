using System.Linq;

namespace NokiaGadgets.Domain;

public sealed class ConnectedDevice
{
    public ConnectedDevice(
        string bluetoothAddress,
        string name,
        bool isConnected,
        int? batteryPercent = null,
        bool isCharging = false,
        AudioLink audioLink = AudioLink.None,
        bool hasMicrophone = false)
    {
        BluetoothAddress = NormalizeAddress(bluetoothAddress);
        Name = name ?? string.Empty;
        IsConnected = isConnected;
        BatteryPercent = NormalizeBattery(Name, isConnected, batteryPercent);
        IsCharging = isConnected && isCharging;
        AudioLink = audioLink;
        HasMicrophone = hasMicrophone;
    }

    public string BluetoothAddress { get; }

    public string Name { get; }

    public bool IsConnected { get; }

    public int? BatteryPercent { get; }

    public bool IsCharging { get; }

    public AudioLink AudioLink { get; }

    public bool HasMicrophone { get; }

    public static ConnectedDevice Create(
        string bluetoothAddress,
        string name,
        bool isConnected,
        int? batteryPercent = null,
        bool isCharging = false,
        AudioLink audioLink = AudioLink.None,
        bool hasMicrophone = false)
    {
        return new ConnectedDevice(
            bluetoothAddress,
            name,
            isConnected,
            batteryPercent,
            isCharging,
            audioLink,
            hasMicrophone);
    }

    public ConnectedDevice WithAudio(AudioLink audioLink, bool hasMicrophone)
    {
        return new ConnectedDevice(
            BluetoothAddress,
            Name,
            IsConnected,
            BatteryPercent,
            IsCharging,
            audioLink,
            hasMicrophone);
    }

    public ConnectedDevice WithConnection(bool isConnected, int? batteryPercent = null, bool isCharging = false)
    {
        return new ConnectedDevice(
            BluetoothAddress,
            Name,
            isConnected,
            batteryPercent,
            isCharging,
            AudioLink,
            HasMicrophone);
    }

    public static bool IsBluetoothAddress(string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            return false;
        }

        var hex = address!.Replace(":", string.Empty).Replace("-", string.Empty).Trim();
        return hex.Length == 12 && hex.All(IsHex);
    }

    public static string NormalizeAddress(string bluetoothAddress)
    {
        if (string.IsNullOrWhiteSpace(bluetoothAddress))
        {
            throw new ArgumentException("Bluetooth address is required.", nameof(bluetoothAddress));
        }

        var hex = bluetoothAddress.Replace(":", string.Empty).Replace("-", string.Empty).Trim().ToUpperInvariant();
        if (hex.Length != 12)
        {
            return bluetoothAddress.Trim().ToUpperInvariant();
        }

        return string.Join(":", Enumerable.Range(0, 6).Select(index => hex.Substring(index * 2, 2)));
    }

    private static int? NormalizeBattery(string name, bool isConnected, int? batteryPercent)
    {
        if (batteryPercent is null)
        {
            return null;
        }

        if (batteryPercent < 0 || batteryPercent > 100)
        {
            return null;
        }

        if (isConnected && batteryPercent == 0 && ReportsImpossibleZeroBattery(name))
        {
            return 100;
        }

        return batteryPercent;
    }

    private static bool ReportsImpossibleZeroBattery(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return false;
        }

        if (ContainsName(name, "Treasure Tag Mini"))
        {
            return true;
        }

        if (ContainsName(name, "Treasure Tag Plus"))
        {
            return false;
        }

        return ContainsName(name, "Treasure Tag") || ContainsName(name, "Nokia Tag");
    }

    private static bool ContainsName(string name, string value)
    {
        return name.IndexOf(value, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static bool IsHex(char character)
    {
        return (character >= '0' && character <= '9')
            || (character >= 'A' && character <= 'F')
            || (character >= 'a' && character <= 'f');
    }
}
