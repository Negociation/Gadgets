using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class DeviceExtraSectionCatalogTests
{
    [Fact]
    public void Wireless_charger_with_battery_adds_a_charging_section_after_connect()
    {
        var page = DevicePageFactory.Create(
            "5C:31:3E:3B:95:9D",
            "Wireless Charger",
            isConnected: true,
            batteryPercent: 64,
            isCharging: true);

        var section = Assert.Single(page.ExtraSections);
        Assert.Equal("carga", section.Id);
        Assert.Equal(DeviceExtraSectionKind.ChargingStatus, section.Kind);
        Assert.Equal("usar", section.InsertAfterOptionId);
        Assert.True(section.IsVisible);
        Assert.Equal(64, section.BatteryPercent);
        Assert.Equal("64%", section.PercentText);
        Assert.Equal("Seu telefone está carregando.", section.StatusText);
        Assert.Equal("\uE8EA", section.StatusGlyph);
        Assert.False(section.ShowsDuration);
    }

    [Fact]
    public void Wireless_charger_ready_to_charge_uses_the_nokia_ready_text()
    {
        var section = Assert.Single(DeviceExtraSectionCatalog.For(
            AccessoryKind.WirelessCharger,
            isConnected: true,
            batteryPercent: 41,
            isCharging: false));

        Assert.Equal("Pronto para carregar.", section.StatusText);
        Assert.Equal("41%", section.PercentText);
    }

    [Fact]
    public void Fully_charged_phone_uses_the_charged_status_text()
    {
        var section = Assert.Single(DeviceExtraSectionCatalog.For(
            AccessoryKind.WirelessCharger,
            isConnected: true,
            batteryPercent: 100,
            isCharging: true));

        Assert.Equal("Seu telefone está carregado.", section.StatusText);
        Assert.Equal("100%", section.PercentText);
    }

    [Fact]
    public void Charging_section_shows_remaining_duration_only_when_a_real_time_is_known()
    {
        var section = Assert.Single(DeviceExtraSectionCatalog.For(
            AccessoryKind.WirelessCharger,
            isConnected: true,
            batteryPercent: 55,
            isCharging: true,
            remainingTime: TimeSpan.FromMinutes(42)));

        Assert.True(section.ShowsDuration);
        Assert.Equal("42 minutos", section.DurationText);
        Assert.Equal("até que esteja completamente carregado", section.DurationHelpText);
    }

    [Fact]
    public void Ready_charger_duration_uses_remaining_battery_help_text()
    {
        var section = Assert.Single(DeviceExtraSectionCatalog.For(
            AccessoryKind.WirelessCharger,
            isConnected: true,
            batteryPercent: 55,
            isCharging: false,
            remainingTime: TimeSpan.FromHours(3)));

        Assert.Equal("3 horas", section.DurationText);
        Assert.Equal("bateria restante", section.DurationHelpText);
    }

    [Theory]
    [InlineData(AccessoryKind.WirelessCharger, false, 64)]
    [InlineData(AccessoryKind.WirelessCharger, true, null)]
    [InlineData(AccessoryKind.Bh121, true, 80)]
    [InlineData(AccessoryKind.TreasureTag, true, 50)]
    public void Charging_section_stays_hidden_without_a_connected_wireless_charger_battery(
        AccessoryKind kind,
        bool isConnected,
        int? batteryPercent)
    {
        Assert.Empty(DeviceExtraSectionCatalog.For(kind, isConnected, batteryPercent, isCharging: false));
    }

    [Fact]
    public void Device_page_without_battery_keeps_the_standard_option_list()
    {
        var page = DevicePageFactory.Create("5C:31:3E:3B:95:9D", "Wireless Charger", isConnected: true);

        Assert.Empty(page.ExtraSections);
        Assert.Equal(new[] { "usar", "fixar", "encontrar", "personalizar" }, page.Options.Select(option => option.Id));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Slim_pen_page_adds_a_windows_ink_settings_section(bool isConnected)
    {
        var page = DevicePageFactory.Create(
            "F5:11:82:D1:F4:A7",
            "Surface Slim Pen 2",
            isConnected,
            batteryPercent: isConnected ? 71 : null);

        var section = Assert.Single(page.ExtraSections);
        Assert.Equal("configuracoes-windows-ink", section.Id);
        Assert.Equal(DeviceExtraSectionKind.WindowsSettingsLaunch, section.Kind);
        Assert.Equal("personalizar", section.InsertAfterOptionId);
        Assert.True(section.IsVisible);
        Assert.Equal("Configurações", section.Title);
        Assert.Equal("Abre as configurações de Caneta e Windows Ink.", section.Description);
        Assert.Equal("ms-settings:pen", section.LaunchUri);
        Assert.Equal("\uE8A7", section.ActionGlyph);
    }

    [Fact]
    public void Other_devices_do_not_add_the_windows_ink_settings_section()
    {
        var page = DevicePageFactory.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 72);

        Assert.DoesNotContain(page.ExtraSections, section => section.Id == "configuracoes-windows-ink");
    }

    [Theory]
    [InlineData("Surface Slim Pen")]
    [InlineData("Surface Pen")]
    [InlineData("Surface Hub 2 Pen")]
    public void Other_surface_pens_also_open_windows_ink_settings(string name)
    {
        var page = DevicePageFactory.Create("AA:BB:CC:DD:EE:01", name, isConnected: false);

        var section = Assert.Single(page.ExtraSections);
        Assert.Equal("configuracoes-windows-ink", section.Id);
        Assert.Equal("ms-settings:pen", section.LaunchUri);
    }

    [Fact]
    public void Overview_inserts_the_windows_ink_settings_section_after_customize()
    {
        var page = DevicePageFactory.Create(
            "F5:11:82:D1:F4:A7",
            "Surface Slim Pen 2",
            isConnected: true,
            batteryPercent: 71);

        var overview = DeviceOverviewComposer.Compose(page.Options, page.ExtraSections, page.NotificationOptions);

        Assert.Equal(
            new[]
            {
                "usar", "fixar", "encontrar", "personalizar", "configuracoes-windows-ink",
                "notificacoes", "notify-on-connect", "notify-on-battery-low",
                "suporte-relacionado", "ajuda-com-dispositivos"
            },
            overview.Select(OverviewId));
    }

    [Fact]
    public void Overview_inserts_the_charging_section_immediately_below_connect()
    {
        var page = DevicePageFactory.Create(
            "5C:31:3E:3B:95:9D",
            "Wireless Charger",
            isConnected: true,
            batteryPercent: 64,
            isCharging: true);

        var overview = DeviceOverviewComposer.Compose(page.Options, page.ExtraSections, page.NotificationOptions);

        Assert.Equal(
            new[] { "usar", "carga", "fixar", "encontrar", "personalizar", "notificacoes", "notify-on-connect", "notification-blink", "notification-exclusions", "notification-focus", "suporte-relacionado", "ajuda-com-dispositivos" },
            overview.Select(OverviewId));
    }

    [Fact]
    public void Overview_adds_the_notifications_category_with_parent_and_battery_extras()
    {
        var page = DevicePageFactory.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 72);
        var overview = DeviceOverviewComposer.Compose(page.Options, page.ExtraSections, page.NotificationOptions);

        Assert.Equal(
            new[] { "usar", "fixar", "encontrar", "personalizar", "notificacoes", "notify-on-connect", "notify-on-battery-low", "suporte-relacionado", "ajuda-com-dispositivos" },
            overview.Select(OverviewId));
        Assert.True(page.NotificationOptions[0].IsParentOption);
    }

    [Fact]
    public void Overview_adds_related_support_after_the_notifications_section()
    {
        var page = DevicePageFactory.Create("F0:65:DD:8F:EE:F5", "Nokia BH-121", isConnected: true, batteryPercent: 72);
        var overview = DeviceOverviewComposer.Compose(page.Options, page.ExtraSections, page.NotificationOptions);
        var ids = overview.Select(OverviewId).ToList();

        Assert.Equal("suporte-relacionado", ids[ids.Count - 2]);
        Assert.Equal("ajuda-com-dispositivos", ids[ids.Count - 1]);
        Assert.True(ids.IndexOf("notify-on-battery-low") < ids.IndexOf("suporte-relacionado"));
    }

    [Fact]
    public void W820bt_page_shows_the_hands_free_battery_percent()
    {
        var page = DevicePageFactory.Create(
            "60:F4:3A:B4:9A:6F",
            "EDIFIER W820BT",
            isConnected: true,
            batteryPercent: 80);

        Assert.Equal("w820bt", page.IconKey);
        Assert.Equal(80, page.BatteryPercent);
        Assert.True(page.ShowsBattery);
        Assert.Contains(page.NotificationOptions, option => option.Id == DeviceNotificationCatalog.BatteryLowOptionId);
    }

    private static string OverviewId(DeviceOverviewItem item)
    {
        return item.Option?.Id
            ?? item.ExtraSection?.Id
            ?? item.NotificationOption?.Id
            ?? (item.IsRelatedSupport ? DeviceRelatedSupportCatalog.SectionId : null)
            ?? (item.CategoryTitle == DeviceNotificationCatalog.CategoryTitle
                ? DeviceNotificationCatalog.CategoryId
                : null)
            ?? (item.CategoryTitle == DeviceRelatedSupportCatalog.CategoryTitleKey
                ? DeviceRelatedSupportCatalog.CategoryId
                : string.Empty);
    }
}
