namespace NokiaGadgets.Core;

public static class AccessoryToastCopy
{
    private const string LowBatterySuffix = "%). Coloque para carregar.";

    public static string LowBatteryBody(string name, int percent)
    {
        return LowBatteryPrefix(name) + percent + LowBatterySuffix;
    }

    public static object[] ArgumentsFor(string title, string body)
    {
        var level = LowBatteryLevel(title, body);
        return level is null
            ? new object[] { title }
            : new object[] { title, level };
    }

    public static string? KeyFor(string? title, string? body)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(body))
        {
            return null;
        }

        if (body == title + " conectado.")
        {
            return UiStringKeys.ToastConnected;
        }

        if (body == title + " desconectado.")
        {
            return UiStringKeys.ToastDisconnected;
        }

        if (LowBatteryLevel(title!, body!) != null)
        {
            return UiStringKeys.ToastBatteryLow;
        }

        if (body == "Tocando de " + title + ".")
        {
            return UiStringKeys.ToastTagRinging;
        }

        if (body == "Você esqueceu " + title + "?")
        {
            return UiStringKeys.ToastLeftBehind;
        }

        if (body == title + " foi movido. Verifique-o agora.")
        {
            return UiStringKeys.ToastMotionAlert;
        }

        return null;
    }

    private static string LowBatteryPrefix(string name)
    {
        return "A bateria de " + name + " está fraca (";
    }

    private static string? LowBatteryLevel(string title, string body)
    {
        var prefix = LowBatteryPrefix(title);
        var length = body.Length - prefix.Length - LowBatterySuffix.Length;
        if (length <= 0
            || !body.StartsWith(prefix, StringComparison.Ordinal)
            || !body.EndsWith(LowBatterySuffix, StringComparison.Ordinal))
        {
            return null;
        }

        return body.Substring(prefix.Length, length);
    }
}
