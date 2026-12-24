namespace NokiaGadgets.Core;

public static class ExclusionAppSearch
{
    public static IReadOnlyList<T> Filter<T>(IEnumerable<T>? apps, string? query, Func<T, string> displayName, Func<T, string> appId)
    {
        var list = apps?.ToList() ?? new List<T>();
        var term = (query ?? string.Empty).Trim();
        if (term.Length == 0)
        {
            return list;
        }

        return list
            .Where(app => Contains(displayName(app), term) || Contains(appId(app), term))
            .ToList();
    }

    public static IReadOnlyList<ExclusionAppChoice> Filter(IEnumerable<ExclusionAppChoice>? apps, string? query)
    {
        return Filter(apps, query, app => app.DisplayName, app => app.AppId);
    }

    private static bool Contains(string? value, string term)
    {
        return !string.IsNullOrEmpty(value)
            && value!.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0;
    }
}
