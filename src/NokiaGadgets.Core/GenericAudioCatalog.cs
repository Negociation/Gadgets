using NokiaGadgets.Domain;

namespace NokiaGadgets.Core;

public static class GenericAudioCatalog
{
    public static bool IsGenericAudio(AccessoryKind kind)
    {
        return kind is AccessoryKind.GenericAudioBluetooth or AccessoryKind.GenericAudioWired;
    }

    public static AccessoryProfile ProfileFor(ConnectedDevice device, string fallbackIconKey)
    {
        if (device.AudioLink == AudioLink.Wired)
        {
            return Wired(device, fallbackIconKey);
        }

        return Bluetooth(device, fallbackIconKey);
    }

    public static AccessoryProfile Bluetooth(ConnectedDevice device, string fallbackIconKey)
    {
        var iconKey = IconKeyFor(AudioLink.Bluetooth, device.HasMicrophone, fallbackIconKey);
        return new AccessoryProfile(
            AccessoryKind.GenericAudioBluetooth,
            string.IsNullOrWhiteSpace(device.Name) ? "Áudio Bluetooth" : device.Name,
            iconKey,
            AccessoryTransport.BleGatt,
            new[]
            {
                new MappedUuid(NokiaUuids.DeviceInformation, "Device Information"),
                new MappedUuid(NokiaUuids.Battery, "Battery")
            },
            new[]
            {
                new MappedUuid(NokiaUuids.DeviceName, "Device Name"),
                new MappedUuid(NokiaUuids.BatteryLevel, "Battery Level")
            },
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }

    public static AccessoryProfile Wired(ConnectedDevice device, string? fallbackIconKey = null)
    {
        return new AccessoryProfile(
            AccessoryKind.GenericAudioWired,
            string.IsNullOrWhiteSpace(device.Name) ? "Áudio com fio" : device.Name,
            IconKeyFor(AudioLink.Wired, device.HasMicrophone, fallbackIconKey),
            AccessoryTransport.Wired,
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            Array.Empty<MappedUuid>(),
            Array.Empty<Guid>());
    }

    public static string IconKeyFor(AudioLink link, bool hasMicrophone, string? fallbackIconKey)
    {
        if (!string.IsNullOrWhiteSpace(fallbackIconKey)
            && !string.Equals(fallbackIconKey, "generic-bluetooth", StringComparison.OrdinalIgnoreCase))
        {
            return fallbackIconKey!;
        }

        if (link == AudioLink.Wired)
        {
            return hasMicrophone ? "generic-audio-mic" : "generic-audio";
        }

        return hasMicrophone ? "generic-audio-bt-mic" : "generic-audio-bt";
    }
}
