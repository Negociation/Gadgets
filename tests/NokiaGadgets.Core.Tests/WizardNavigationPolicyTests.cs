using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class WizardNavigationPolicyTests
{
    [Fact]
    public void Completing_a_wizard_drops_it_from_the_back_stack_so_device_back_returns_home()
    {
        var backStack = WizardNavigationPolicy.WithoutWizardPages(new[] { "devices", "wizard" });

        Assert.Equal(new[] { "devices" }, backStack);
        Assert.DoesNotContain("wizard", backStack);
    }

    [Fact]
    public void Leaving_a_wizard_clears_forward_so_the_setup_page_cannot_be_reopened_from_the_stack()
    {
        var forwardStack = WizardNavigationPolicy.ForwardStackAfterLeavingWizard(new[] { "wizard" });

        Assert.Empty(forwardStack);
    }

    [Fact]
    public void Opening_the_real_wizard_drops_the_pre_wizard_from_the_back_stack()
    {
        var backStack = WizardNavigationPolicy.WithoutPreWizardPages(new[] { "devices", "prewizard" });

        Assert.Equal(new[] { "devices" }, backStack);
        Assert.DoesNotContain("prewizard", backStack);
    }

    [Fact]
    public void Completing_a_wizard_also_drops_any_leftover_pre_wizard()
    {
        var backStack = WizardNavigationPolicy.WithoutWizardPages(new[] { "devices", "prewizard", "wizard" });

        Assert.Equal(new[] { "devices" }, backStack);
        Assert.DoesNotContain("prewizard", backStack);
        Assert.DoesNotContain("wizard", backStack);
    }
}
