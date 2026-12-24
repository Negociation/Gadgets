namespace NokiaGadgets.Core;

public static class DeviceSearch
{
    public static IReadOnlyList<DeviceGridItem> Filter(IEnumerable<DeviceGridItem> items, string? query)
    {
        var list = items?.ToList() ?? new List<DeviceGridItem>();
        var term = (query ?? string.Empty).Trim();
        if (term.Length == 0)
        {
            return list;
        }

        return list
            .Where(item => item.IsAddDevice
                || item.DisplayName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0
                || item.HardwareName.IndexOf(term, StringComparison.OrdinalIgnoreCase) >= 0)
            .ToList();
    }
}
