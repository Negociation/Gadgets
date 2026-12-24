using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NotificationAppIdentityTests
{
    [Fact]
    public void Packaged_app_id_exposes_the_package_family_name()
    {
        Assert.Equal(
            "Microsoft.ScreenSketch_8wekyb3d8bbwe",
            NotificationAppIdentity.PackageFamilyName("Microsoft.ScreenSketch_8wekyb3d8bbwe!App"));
        Assert.True(NotificationAppIdentity.HasPackageFamilyName("91750D7E.Slack_8she8kybcnzg4!Slack"));
    }

    [Fact]
    public void Unpackaged_app_id_has_no_package_family_name()
    {
        Assert.Null(NotificationAppIdentity.PackageFamilyName("Anysphere.Cursor"));
        Assert.False(NotificationAppIdentity.HasPackageFamilyName("Anysphere.Cursor"));
        Assert.False(NotificationAppIdentity.HasPackageFamilyName(" "));
    }

    [Fact]
    public void Nokia_gadgets_exclusion_icon_uses_the_small_logo_asset()
    {
        Assert.True(NotificationAppCatalog.UsesOwnLogo("NokiaGadgets.Uwp_x0pjpdht0k6c4!App"));
        Assert.Equal("ms-appx:///Assets/SmallLogo.png", NotificationAppCatalog.OwnLogoUri);
        Assert.False(NotificationAppCatalog.UsesOwnLogo("Anysphere.Cursor"));
    }
}
