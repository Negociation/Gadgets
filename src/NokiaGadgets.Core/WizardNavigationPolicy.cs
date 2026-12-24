namespace NokiaGadgets.Core;

public static class WizardNavigationPolicy
{
    public const string WizardRoute = "wizard";
    public const string PreWizardRoute = "prewizard";

    public static IReadOnlyList<string> WithoutWizardPages(IEnumerable<string> routes)
    {
        if (routes is null)
        {
            throw new ArgumentNullException(nameof(routes));
        }

        return routes
            .Where(route => !IsWizard(route) && !IsPreWizard(route))
            .ToList();
    }

    public static IReadOnlyList<string> WithoutPreWizardPages(IEnumerable<string> routes)
    {
        if (routes is null)
        {
            throw new ArgumentNullException(nameof(routes));
        }

        return routes
            .Where(route => !IsPreWizard(route))
            .ToList();
    }

    public static IReadOnlyList<string> ForwardStackAfterLeavingWizard(IEnumerable<string> forwardStack)
    {
        if (forwardStack is null)
        {
            throw new ArgumentNullException(nameof(forwardStack));
        }

        return Array.Empty<string>();
    }

    public static bool IsWizard(string? route)
    {
        return string.Equals(route, WizardRoute, StringComparison.OrdinalIgnoreCase);
    }

    public static bool IsPreWizard(string? route)
    {
        return string.Equals(route, PreWizardRoute, StringComparison.OrdinalIgnoreCase);
    }
}
