using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using SQLitePCL;

namespace NokiaGadgets.Core.Tests;

public sealed class GenericAudioCatalogTests : IDisposable
{
    private readonly string _databasePath;

    public GenericAudioCatalogTests()
    {
        Batteries_V2.Init();
        _databasePath = Path.Combine(Path.GetTempPath(), "nokia-gadgets-generic-audio-" + Guid.NewGuid().ToString("N") + ".db");
    }

    [Fact]
    public void Unmapped_bluetooth_audio_uses_generic_audio_kind_and_only_name_plus_battery_gatt()
    {
        var device = ConnectedDevice.Create(
            "11:22:33:44:55:66",
            "Office Headset",
            isConnected: true,
            batteryPercent: 72,
            audioLink: AudioLink.Bluetooth,
            hasMicrophone: true);

        var profile = NokiaAccessoryCatalog.Resolve(device);

        Assert.Equal(AccessoryKind.GenericAudioBluetooth, profile.Kind);
        Assert.Equal("generic-audio-bt-mic", profile.IconKey);
        Assert.Equal(AccessoryTransport.BleGatt, profile.Transport);
        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.DeviceInformation);
        Assert.Contains(profile.GattServices, item => item.Uuid == NokiaUuids.Battery);
        Assert.Contains(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.BatteryLevel);
        Assert.DoesNotContain(profile.GattCharacteristics, item => item.Uuid == NokiaUuids.SerialNumber);
        Assert.Empty(profile.RfcommServices);
    }

    [Fact]
    public void Unmapped_bluetooth_speaker_without_mic_uses_the_audio_no_mic_art()
    {
        var device = ConnectedDevice.Create(
            "11:22:33:44:55:67",
            "Office Speaker",
            isConnected: true,
            audioLink: AudioLink.Bluetooth,
            hasMicrophone: false);

        var profile = NokiaAccessoryCatalog.Resolve(device);

        Assert.Equal(AccessoryKind.GenericAudioBluetooth, profile.Kind);
        Assert.Equal("generic-audio-bt", profile.IconKey);
    }

    [Fact]
    public void Mapped_nokia_headset_stays_on_its_own_kind_even_when_marked_as_audio()
    {
        var device = ConnectedDevice.Create(
            "F0:65:DD:8F:EE:F5",
            "Nokia BH-121",
            isConnected: true,
            audioLink: AudioLink.Bluetooth,
            hasMicrophone: true);

        var profile = NokiaAccessoryCatalog.Resolve(device);

        Assert.Equal(AccessoryKind.Bh121, profile.Kind);
        Assert.Equal("guru", profile.IconKey);
    }

    [Fact]
    public void Unmapped_jbl_bluetooth_audio_keeps_the_jbl_wordmark()
    {
        var device = ConnectedDevice.Create(
            "11:22:33:44:55:68",
            "JBL",
            isConnected: true,
            audioLink: AudioLink.Bluetooth);

        var profile = NokiaAccessoryCatalog.Resolve(device);

        Assert.Equal(AccessoryKind.GenericAudioBluetooth, profile.Kind);
        Assert.Equal("jbl", profile.IconKey);
    }

    [Fact]
    public void Physical_wired_audio_uses_the_wired_generic_audio_kind()
    {
        var device = ConnectedDevice.Create(
            "AUDIO:USB-HEADSET-1",
            "Headphones (USB Audio Device)",
            isConnected: true,
            audioLink: AudioLink.Wired,
            hasMicrophone: true);

        var profile = NokiaAccessoryCatalog.Resolve(device);

        Assert.Equal(AccessoryKind.GenericAudioWired, profile.Kind);
        Assert.Equal("generic-audio-mic", profile.IconKey);
        Assert.Equal(AccessoryTransport.Wired, profile.Transport);
        Assert.Empty(profile.GattServices);
    }

    [Fact]
    public void Name_only_resolve_still_leaves_unmapped_devices_as_unknown()
    {
        var profile = NokiaAccessoryCatalog.Resolve("Office Headset");

        Assert.Equal(AccessoryKind.Unknown, profile.Kind);
        Assert.Equal("generic-bluetooth", profile.IconKey);
    }

    [Fact]
    public void Xbox_controller_headset_keeps_the_xbox_tile_art()
    {
        var named = NokiaAccessoryCatalog.Resolve("Fones de ouvido (Xbox Controller)");
        Assert.Equal("xbox-bt", named.IconKey);

        var device = ConnectedDevice.Create(
            "11:22:33:44:55:69",
            "Fones de ouvido (Xbox Controller)",
            isConnected: true,
            audioLink: AudioLink.Bluetooth,
            hasMicrophone: true);
        var profile = NokiaAccessoryCatalog.Resolve(device);

        Assert.Equal(AccessoryKind.GenericAudioBluetooth, profile.Kind);
        Assert.Equal("xbox-bt", profile.IconKey);
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/xbox-bt.png", ListingTileIcon.UriFor(profile.IconKey));
    }

    [Fact]
    public void Xbox_wired_controller_headset_keeps_the_xbox_tile_art()
    {
        var device = ConnectedDevice.Create(
            "AUDIO:A2616253C5AE8C39",
            "Fones de ouvido (Xbox Controller)",
            isConnected: false,
            audioLink: AudioLink.Wired,
            hasMicrophone: true);
        var profile = NokiaAccessoryCatalog.Resolve(device);
        var tile = Assert.Single(DeviceTileFactory.Create(new[] { device }));

        Assert.Equal(AccessoryKind.GenericAudioWired, profile.Kind);
        Assert.Equal("xbox-bt", profile.IconKey);
        Assert.Equal(AccessoryTransport.Wired, profile.Transport);
        Assert.Equal("xbox-bt", tile.IconKey);
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/xbox-bt.png", ListingTileIcon.UriFor(tile.IconKey));
    }

    [Fact]
    public void Wired_identity_without_audio_link_still_resolves_as_wired_audio()
    {
        var usb = ConnectedDevice.Create(
            "AUDIO:35524175C48927FF",
            "Alto-falantes (USB Audio Device)",
            isConnected: true,
            hasMicrophone: true);
        var usbProfile = NokiaAccessoryCatalog.Resolve(usb);
        var usbTile = Assert.Single(DeviceTileFactory.Create(new[] { usb }));

        Assert.Equal(AccessoryKind.GenericAudioWired, usbProfile.Kind);
        Assert.Equal("generic-audio-mic", usbProfile.IconKey);
        Assert.Equal("generic-audio-mic", usbTile.IconKey);

        var xbox = ConnectedDevice.Create(
            "AUDIO:A2616253C5AE8C39",
            "Fones de ouvido (Xbox Controller)",
            isConnected: false,
            hasMicrophone: true);
        var xboxProfile = NokiaAccessoryCatalog.Resolve(xbox);

        Assert.Equal(AccessoryKind.GenericAudioWired, xboxProfile.Kind);
        Assert.Equal("xbox-bt", xboxProfile.IconKey);
        Assert.Equal(AccessoryTransport.Wired, xboxProfile.Transport);
    }

    [Fact]
    public void Listing_tile_for_unmapped_bluetooth_audio_uses_the_generic_audio_icon()
    {
        var tiles = DeviceTileFactory.Create(new[]
        {
            ConnectedDevice.Create(
                "11:22:33:44:55:66",
                "Office Headset",
                isConnected: true,
                batteryPercent: 40,
                audioLink: AudioLink.Bluetooth,
                hasMicrophone: true)
        });

        var tile = Assert.Single(tiles);
        Assert.Equal(AccessoryKind.GenericAudioBluetooth, tile.Kind);
        Assert.Equal("generic-audio-bt-mic", tile.IconKey);
        Assert.Equal(40, tile.BatteryPercent);
    }

    [Fact]
    public void Generic_audio_exposes_audio_media_and_optional_battery()
    {
        Assert.True(AccessoryMediaCatalog.For(AccessoryKind.GenericAudioBluetooth).HasAudio);
        Assert.True(AccessoryMediaCatalog.For(AccessoryKind.GenericAudioWired).HasAudio);
        Assert.True(AccessoryBatteryCatalog.HasAccessoryBattery(AccessoryKind.GenericAudioBluetooth));
        Assert.False(AccessoryBatteryCatalog.HasAccessoryBattery(AccessoryKind.GenericAudioWired));
    }

    [Fact]
    public void Generic_audio_customize_only_keeps_the_local_accessory_name()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.GenericAudioBluetooth);

        Assert.Equal(new[] { "Usar", "Encontrar", "Personalizar" }, experience.Pivots.Select(pivot => pivot.Title));
        Assert.Single(experience.CustomizeOptions);
        Assert.Equal("accessory-name", experience.CustomizeOptions[0].Id);
        Assert.DoesNotContain(experience.CustomizeOptions, option => option.CharacteristicUuid != null);
    }

    [Fact]
    public void Find_pin_uses_the_nokia_generic_bluetooth_audio_glyph()
    {
        Assert.Equal(
            "ms-appx:///Assets/Devices/Find/Find_Generic_AudioWithMic.png",
            FindMapPinIcon.UriFor("generic-audio-bt-mic", AccessoryKind.GenericAudioBluetooth));
        Assert.Equal(
            "ms-appx:///Assets/Devices/Find/Find_Generic_AudioNoMic.png",
            FindMapPinIcon.UriFor("generic-audio-bt", AccessoryKind.GenericAudioBluetooth));
    }

    [Fact]
    public void Listing_uses_the_device_hub_generic_audio_tile_art()
    {
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/generic-audio-bt-mic.png", ListingTileIcon.UriFor("generic-audio-bt-mic"));
        Assert.Equal("ms-appx:///Assets/Devices/Tiles/generic-audio-bt.png", ListingTileIcon.UriFor("generic-audio-bt"));
        Assert.Equal("ms-appx:///Assets/Devices/generic-audio-mic.png", ListingTileIcon.UriForHero("generic-audio-mic"));
        Assert.Equal("ms-appx:///Assets/Devices/List/generic-audio-mic.png", ListingTileIcon.UriForList("generic-audio-mic"));
        Assert.Equal("ms-appx:///Assets/Devices/List/generic-audio.png", ListingTileIcon.UriForList("generic-audio"));
    }

    [Fact]
    public void Auto_wizard_and_add_device_accept_unmapped_bluetooth_audio()
    {
        Assert.True(AutoWizardPolicy.IsCompatible("Office Headset", isBluetoothAudio: true));
        Assert.True(UnpairedAccessoryDiscovery.ShouldList("Office Headset", isBluetoothAudio: true));
        Assert.False(AutoWizardPolicy.IsCompatible("Office Headset"));
        Assert.False(UnpairedAccessoryDiscovery.ShouldList("Random Mouse"));
        Assert.True(AutoWizardPolicy.ShouldLaunch(true, true, false, false, "Office Headset", isBluetoothAudio: true));
    }

    [Fact]
    public void Bluetooth_audio_is_detected_from_class_of_device_hands_free_or_windows_endpoint()
    {
        Assert.True(GenericAudioDiscovery.IsBluetoothAudio(classOfDevice: 0x240404, hasHandsFree: false, hasAudioEndpoint: false));
        Assert.True(GenericAudioDiscovery.IsBluetoothAudio(classOfDevice: null, hasHandsFree: true, hasAudioEndpoint: false));
        Assert.True(GenericAudioDiscovery.IsBluetoothAudio(classOfDevice: null, hasHandsFree: false, hasAudioEndpoint: true));
        Assert.False(GenericAudioDiscovery.IsBluetoothAudio(classOfDevice: 0x002580, hasHandsFree: false, hasAudioEndpoint: false));
    }

    [Fact]
    public void Wired_listing_keeps_physical_headsets_and_usb_audio_and_skips_internal_or_hdmi()
    {
        Assert.True(GenericAudioDiscovery.IsPhysicalWiredAudio("Headphones (USB Audio Device)", @"\\?\USB#VID_1234"));
        Assert.True(GenericAudioDiscovery.IsPhysicalWiredAudio("Headset (Realtek Audio)", @"\\?\HDAUDIO#FUNC_01"));
        Assert.True(GenericAudioDiscovery.IsPhysicalWiredAudio("Speakers (USB Audio Device)", @"\\?\USB#VID_0B05"));
        Assert.False(GenericAudioDiscovery.IsPhysicalWiredAudio("Alto-falantes (Realtek High Definition Audio)", @"\\?\HDAUDIO#FUNC_01"));
        Assert.False(GenericAudioDiscovery.IsPhysicalWiredAudio("Digital Audio (HDMI)", @"\\?\HDAUDIO#HDMI"));
        Assert.False(GenericAudioDiscovery.IsPhysicalWiredAudio("Headset (WH-1000XM5)", @"\\?\BTHENUM#{0000110b}"));
        Assert.False(GenericAudioDiscovery.IsPhysicalWiredAudio("Stereo Mix (Realtek Audio)", @"\\?\HDAUDIO#FUNC_01"));
    }

    [Fact]
    public void Scanner_merge_marks_unmapped_bluetooth_audio_and_adds_wired_devices()
    {
        var bluetooth = new[]
        {
            ConnectedDevice.Create("11:22:33:44:55:66", "Office Headset", isConnected: true, batteryPercent: 55),
            ConnectedDevice.Create("AA:AA:AA:AA:AA:01", "Treasure Tag", isConnected: true)
        };
        var endpoints = new[]
        {
            new AudioEndpointSnapshot("bt-1", "Headset (Office Headset)", isRender: true, isEnabled: true),
            new AudioEndpointSnapshot("bt-2", "Headset Microphone (Office Headset)", isRender: false, isEnabled: true),
            new AudioEndpointSnapshot("wired-1", "Headphones (USB Audio Device)", isRender: true, isEnabled: true),
            new AudioEndpointSnapshot("hdmi-1", "Digital Audio (HDMI)", isRender: true, isEnabled: true),
            new AudioEndpointSnapshot("spk-1", "Alto-falantes (Realtek High Definition Audio)", isRender: true, isEnabled: true),
            new AudioEndpointSnapshot("brio-1", "Microphone (Logitech BRIO)", isRender: false, isEnabled: true)
        };

        var merged = GenericAudioDiscovery.Merge(
            bluetooth,
            endpoints,
            handsFreeAddresses: new[] { "11:22:33:44:55:66" },
            classOfDeviceByAddress: new Dictionary<string, uint>());

        var headset = Assert.Single(merged, device => device.Name == "Office Headset");
        Assert.Equal(AudioLink.Bluetooth, headset.AudioLink);
        Assert.True(headset.HasMicrophone);
        Assert.Equal(55, headset.BatteryPercent);

        var tag = Assert.Single(merged, device => device.Name == "Treasure Tag");
        Assert.Equal(AudioLink.None, tag.AudioLink);

        var wired = Assert.Single(merged, device => device.AudioLink == AudioLink.Wired);
        Assert.Equal("Headphones (USB Audio Device)", wired.Name);
        Assert.True(wired.IsConnected);
        Assert.StartsWith("AUDIO:", wired.BluetoothAddress);
        Assert.DoesNotContain("\\", wired.BluetoothAddress);
        Assert.DoesNotContain("#", wired.BluetoothAddress);
        Assert.DoesNotContain("?", wired.BluetoothAddress);
        Assert.DoesNotContain(merged, device => device.Name.IndexOf("HDMI", StringComparison.OrdinalIgnoreCase) >= 0);
        Assert.DoesNotContain(merged, device => device.Name.IndexOf("Realtek", StringComparison.OrdinalIgnoreCase) >= 0);
        Assert.DoesNotContain(merged, device => device.Name.IndexOf("Logitech BRIO", StringComparison.OrdinalIgnoreCase) >= 0);
    }

    [Fact]
    public async Task Store_roundtrips_audio_link_so_listing_survives_sqlite_reload()
    {
        var store = new SqliteDeviceStore(_databasePath);
        await store.InitializeAsync();
        await store.SaveAsync(new[]
        {
            ConnectedDevice.Create(
                "11:22:33:44:55:66",
                "Office Headset",
                isConnected: true,
                batteryPercent: 33,
                audioLink: AudioLink.Bluetooth,
                hasMicrophone: true)
        });

        var loaded = Assert.Single(await store.LoadAsync());
        var tile = Assert.Single(DeviceTileFactory.Create(new[] { loaded }));

        Assert.Equal(AudioLink.Bluetooth, loaded.AudioLink);
        Assert.True(loaded.HasMicrophone);
        Assert.Equal(AccessoryKind.GenericAudioBluetooth, tile.Kind);
        Assert.Equal("generic-audio-bt-mic", tile.IconKey);
    }

    [Fact]
    public void Generic_audio_kinds_use_the_generic_view_model_family()
    {
        Assert.Equal(DeviceViewModelFamily.Generic, DeviceViewModelCatalog.For(AccessoryKind.GenericAudioBluetooth));
        Assert.Equal(DeviceViewModelFamily.Generic, DeviceViewModelCatalog.For(AccessoryKind.GenericAudioWired));
    }

    public void Dispose()
    {
        try
        {
            if (File.Exists(_databasePath))
            {
                File.Delete(_databasePath);
            }
        }
        catch (IOException)
        {
        }
    }
}
