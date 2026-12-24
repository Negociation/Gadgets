using System;
using System.Globalization;

namespace NokiaGadgets.Core;

public static class FindMapsUri
{
    public static string ToBingMapsUri(double latitude, double longitude, string? name = null)
    {
        var lat = FormatCoord(latitude);
        var lng = FormatCoord(longitude);
        var cp = lat + "~" + lng;
        if (string.IsNullOrWhiteSpace(name))
        {
            return "bingmaps:?cp=" + cp + "&lvl=16";
        }

        var point = "point." + lat + "_" + lng + "_" + Uri.EscapeDataString(name!.Trim().Replace(' ', '_'));
        return "bingmaps:?cp=" + cp + "&lvl=16&collection=" + point;
    }

    private static string FormatCoord(double value)
    {
        return value.ToString("0.######", CultureInfo.InvariantCulture);
    }
}
