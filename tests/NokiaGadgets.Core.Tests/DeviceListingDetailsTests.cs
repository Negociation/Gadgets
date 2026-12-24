using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceListingDetailsTests
{
    [Fact]
    public void Details_keep_the_full_display_name_and_hardware_summary()
    {
        var details = DeviceListingDetails.From(
            displayName: "Caixa da sala com nome bem longo",
            hardwareName: "Alto-falantes (USB Audio Device)",
            bluetoothAddress: "AUDIO:35524175C48927FF",
            isConnected: true,
            batteryPercent: null,
            lastLocation: "Rua Amapá, Medianeira",
            storedSerial: null,
            storedFirmware: null,
            storedSoftware: null);

        Assert.Equal("Caixa da sala com nome bem longo", details.DisplayName);
        Assert.Equal("Alto-falantes (USB Audio Device)", details.HardwareName);
        Assert.True(details.ShowsHardwareName);
        Assert.True(details.IsConnected);
        Assert.False(details.ShowsSerial);
        Assert.False(details.ShowsAddress);
        Assert.True(details.ShowsLastLocation);
    }

    [Fact]
    public void Nfc_details_show_the_serial_number_as_readonly_identity()
    {
        var details = DeviceListingDetails.From(
            displayName: "Nokia DT-910",
            hardwareName: "Nokia DT-910",
            bluetoothAddress: "NFC:000000000910",
            isConnected: true,
            batteryPercent: null,
            lastLocation: null,
            storedSerial: null,
            storedFirmware: null,
            storedSoftware: null);

        Assert.True(details.ShowsSerial);
        Assert.Equal("000000000910", details.SerialNumber);
        Assert.False(details.ShowsHardwareName);
    }

    [Fact]
    public void Surface_details_show_cached_serial_firmware_and_software()
    {
        var details = DeviceListingDetails.From(
            displayName: "Surface Slim Pen 2",
            hardwareName: "Surface Slim Pen 2",
            bluetoothAddress: "F5:11:82:D1:F4:A7",
            isConnected: false,
            batteryPercent: 64,
            lastLocation: null,
            storedSerial: "0F2TV3J2123456",
            storedFirmware: "2.1.0",
            storedSoftware: "1.0.4");

        Assert.True(details.ShowsSerial);
        Assert.Equal("0F2TV3J2123456", details.SerialNumber);
        Assert.True(details.ShowsFirmware);
        Assert.Equal("2.1.0", details.FirmwareVersion);
        Assert.True(details.ShowsSoftware);
        Assert.Equal("1.0.4", details.SoftwareVersion);
        Assert.True(details.ShowsAddress);
        Assert.Equal("F5:11:82:D1:F4:A7", details.Address);
        Assert.True(details.ShowsBattery);
        Assert.Equal(64, details.BatteryPercent);
    }
}
