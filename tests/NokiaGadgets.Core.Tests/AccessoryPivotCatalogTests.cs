using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class AccessoryPivotCatalogTests
{
    [Theory]
    [InlineData(AccessoryKind.Bh121)]
    [InlineData(AccessoryKind.TreasureTag)]
    [InlineData(AccessoryKind.WirelessCharger)]
    [InlineData(AccessoryKind.Unknown)]
    public void Every_device_page_has_use_find_and_customize_pivots(AccessoryKind kind)
    {
        var experience = AccessoryPivotCatalog.For(kind);

        Assert.Equal(new[] { "Usar", "Encontrar", "Personalizar" }, experience.Pivots.Select(pivot => pivot.Title));
    }

    [Fact]
    public void Treasure_tag_customize_exposes_device_hub_gatt_commands()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.TreasureTag);

        Assert.Contains(experience.FindActions, action => action.Id == "play-alert" && action.CharacteristicUuid == NokiaUuids.AlertLevel);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "link-loss-alert" && option.CharacteristicUuid == NokiaUuids.AlertLevel);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "rssi-threshold" && option.CharacteristicUuid == NokiaUuids.RssiThreshold);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "proximity-audio" && option.CharacteristicUuid == NokiaUuids.ProximityAudio);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == QuietTimePolicy.EnabledOptionId && option.ControlKind == CustomizeControlKind.Toggle);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == QuietTimePolicy.StartOptionId && option.ControlKind == CustomizeControlKind.Time);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == QuietTimePolicy.EndOptionId && option.ControlKind == CustomizeControlKind.Time);
        Assert.DoesNotContain(experience.CustomizeOptions, option => option.CharacteristicUuid == NokiaUuids.SoftwareReset);
    }

    [Fact]
    public void Treasure_tag_plus_includes_motion_sensor_customize()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.Valora);

        Assert.Contains(experience.CustomizeOptions, option => option.Id == "motion-detection" && option.CharacteristicUuid == NokiaUuids.ValoraSettings);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "motion-threshold" && option.CharacteristicUuid == NokiaUuids.MotionSensorThreshold);
    }

    [Fact]
    public void Wireless_charger_customize_maps_myrsky_gatt_and_skips_factory_restore()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.WirelessCharger);

        Assert.Contains(experience.CustomizeOptions, option => option.Id == "day-brightness" && option.CharacteristicUuid == NokiaUuids.MyrskyLightIntensity && option.ControlKind == CustomizeControlKind.Choice);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "night-brightness" && option.CharacteristicUuid == NokiaUuids.MyrskyLightIntensity && option.ControlKind == CustomizeControlKind.Choice);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "night-start" && option.ControlKind == CustomizeControlKind.Time);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "night-end" && option.ControlKind == CustomizeControlKind.Time);
        Assert.DoesNotContain(experience.CustomizeOptions, option => option.Id == "brightness");
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "battery-low-blink" && option.CharacteristicUuid == NokiaUuids.MyrskyBatteryLow);
        Assert.DoesNotContain(experience.CustomizeOptions, option => option.Id == "notification-blink");
        Assert.DoesNotContain(experience.CustomizeOptions, option => option.CharacteristicUuid == NokiaUuids.MyrskyRestoreFactory);
    }

    [Fact]
    public void Bh121_customize_lists_device_hub_options_without_gatt_writes()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.Bh121);

        Assert.Contains(experience.CustomizeOptions, option => option.Id == "voice-language");
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "multi-connection");
        Assert.All(experience.CustomizeOptions, option => Assert.Null(option.CharacteristicUuid));
        Assert.Empty(experience.FindActions);
    }

    [Fact]
    public void Bh121_voice_prompts_are_english_and_chinese_only()
    {
        Assert.Equal(new[] { DeviceChoiceIds.English, DeviceChoiceIds.Chinese }, VoicePromptLanguages.For(AccessoryKind.Bh121));
    }

    [Fact]
    public void W820bt_customize_keeps_the_standard_classic_name_option()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.W820Bt);

        Assert.Equal(new[] { "Usar", "Encontrar", "Personalizar" }, experience.Pivots.Select(pivot => pivot.Title));
        Assert.Equal(new[] { "accessory-name" }, experience.CustomizeOptions.Select(option => option.Id));
        Assert.DoesNotContain(experience.CustomizeOptions, option => option.Id == "voice-language");
    }

    [Fact]
    public void Surface_pen_customize_exposes_the_local_pressure_slider()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.SurfaceSlimPen2);
        var slider = Assert.Single(experience.CustomizeOptions, option => option.Id == "pen-pressure");

        Assert.Equal(CustomizeControlKind.Slider, slider.ControlKind);
        Assert.Equal(1, slider.Minimum);
        Assert.Equal(12, slider.Maximum);
        Assert.Null(slider.CharacteristicUuid);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == "accessory-name");
        Assert.Empty(experience.FindActions);
    }
}
