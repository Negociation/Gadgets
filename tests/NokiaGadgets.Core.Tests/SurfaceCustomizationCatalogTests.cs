using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class SurfaceCustomizationCatalogTests
{
    [Theory]
    [InlineData("Surface Arc Mouse")]
    [InlineData("Surface Precision Mouse")]
    [InlineData("Surface Mobile Mouse")]
    [InlineData("Surface Mouse")]
    public void Surface_mice_open_windows_mouse_settings(string name)
    {
        var page = DevicePageFactory.Create("AA:BB:CC:DD:EE:11", name, isConnected: true, batteryPercent: 80);

        var section = Assert.Single(page.ExtraSections, item => item.Id == "configuracoes-mouse");
        Assert.Equal(DeviceExtraSectionKind.WindowsSettingsLaunch, section.Kind);
        Assert.Equal("personalizar", section.InsertAfterOptionId);
        Assert.Equal("ms-settings:mousetouchpad", section.LaunchUri);
    }

    [Theory]
    [InlineData("Surface Arc Mouse")]
    [InlineData("Surface Precision Mouse")]
    [InlineData("Surface Mobile Mouse")]
    public void Mkc_mice_offer_mouse_and_keyboard_center(string name)
    {
        var page = DevicePageFactory.Create("AA:BB:CC:DD:EE:12", name, isConnected: true, batteryPercent: 80);

        var section = Assert.Single(page.ExtraSections, item => item.Id == "mouse-keyboard-center");
        Assert.Equal(SurfaceMouseKeyboardCenter.InstallUri, section.LaunchUri);
    }

    [Fact]
    public void Surface_mouse_does_not_offer_mouse_and_keyboard_center()
    {
        var page = DevicePageFactory.Create("AA:BB:CC:DD:EE:13", "Surface Mouse", isConnected: true, batteryPercent: 69);

        Assert.DoesNotContain(page.ExtraSections, item => item.Id == "mouse-keyboard-center");
    }

    [Theory]
    [InlineData("Surface Keyboard")]
    [InlineData("Surface Ergonomic Keyboard")]
    [InlineData("Surface Keyboard with Fingerprint")]
    public void Surface_keyboards_open_windows_typing_settings(string name)
    {
        var page = DevicePageFactory.Create("AA:BB:CC:DD:EE:14", name, isConnected: true, batteryPercent: 80);

        var section = Assert.Single(page.ExtraSections, item => item.Id == "configuracoes-teclado");
        Assert.Equal("ms-settings:typing", section.LaunchUri);
        Assert.DoesNotContain(page.ExtraSections, item => item.Id == "configuracoes-windows-ink");
    }

    [Fact]
    public void Configurable_surface_mouse_exposes_dpi_wheel_and_reset()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.SurfaceMouse, productId: SurfaceHidCatalog.Mouse2022ProductId);

        Assert.Contains(experience.CustomizeOptions, option => option.Id == SurfaceMouseSettings.DpiOptionId);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == SurfaceMouseSettings.ReverseWheelOptionId);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == SurfaceMouseSettings.ResetOptionId);
        Assert.DoesNotContain(experience.CustomizeOptions, option => option.Id == SurfaceMouseSettings.ButtonAssignmentOptionId);
    }

    [Fact]
    public void Oro_surface_mouse_also_exposes_button_assignment()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.SurfaceMouse, productId: SurfaceHidCatalog.Mouse895OroProductId);

        Assert.Contains(experience.CustomizeOptions, option => option.Id == SurfaceMouseSettings.ButtonAssignmentOptionId);
    }

    [Fact]
    public void First_generation_surface_mouse_keeps_only_the_accessory_name()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.SurfaceMouse, productId: SurfaceHidCatalog.Mouse1stGenProductId);

        Assert.Equal(new[] { "accessory-name" }, experience.CustomizeOptions.Select(option => option.Id));
    }

    [Fact]
    public void Keyboard_2022_exposes_the_emoji_key_and_reset()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.SurfaceKeyboard, productId: SurfaceHidCatalog.Keyboard2022ProductId);

        Assert.Contains(experience.CustomizeOptions, option => option.Id == SurfaceKeyboardSettings.EmojiKeyOptionId);
        Assert.Contains(experience.CustomizeOptions, option => option.Id == SurfaceKeyboardSettings.ResetOptionId);
    }

    [Fact]
    public void Ergonomic_keyboard_keeps_only_the_accessory_name()
    {
        var experience = AccessoryPivotCatalog.For(AccessoryKind.SurfaceErgonomicKeyboard);

        Assert.Equal(new[] { "accessory-name" }, experience.CustomizeOptions.Select(option => option.Id));
    }
}
