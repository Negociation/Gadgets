using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class DeviceTileNaming
{
        public static DeviceTileNames Resolve(ConnectedDevice device, string? customName)
    {
        return Resolve(device, customName, "Conectado", "Desconectado");
    }

    public static DeviceTileNames Resolve(
        ConnectedDevice device,
        string? customName,
        string connectedLabel,
        string disconnectedLabel)
    {
        if (device is null)
        {
            throw new ArgumentNullException(nameof(device));
        }

        var profile = NokiaAccessoryCatalog.Resolve(device);
        var wizard = DeviceWizardCatalog.For(profile.Kind, device);
        var displayName = string.IsNullOrWhiteSpace(customName) ? wizard.DefaultName : customName!.Trim();
        var hardwareName = HardwareNameFor(profile, device.Name);
        var status = StatusText(device, connectedLabel, disconnectedLabel);
        return new DeviceTileNames(displayName, hardwareName, hardwareName + " • " + status);
    }

    public static string HardwareNameFor(AccessoryProfile profile, string? bluetoothName)
    {
        if (profile.Kind == AccessoryKind.WirelessCharger)
        {
            if (!string.IsNullOrWhiteSpace(bluetoothName)
                && bluetoothName!.IndexOf("DT-903", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                return bluetoothName!.Trim();
            }

            return "Nokia DT-903";
        }

        if (!string.IsNullOrWhiteSpace(bluetoothName))
        {
            return bluetoothName!.Trim();
        }

        return profile.DisplayName;
    }

    private static string StatusText(ConnectedDevice device, string connectedLabel, string disconnectedLabel)
    {
        if (!device.IsConnected)
        {
            return disconnectedLabel;
        }

        if (device.BatteryPercent is int percent)
        {
            return percent + "%";
        }

        return connectedLabel;
    }
}
