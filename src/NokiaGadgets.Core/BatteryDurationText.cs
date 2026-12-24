namespace NokiaGadgets.Core;

public static class BatteryDurationText
{
    public static string Format(TimeSpan? remainingTime)
    {
        if (remainingTime is null)
        {
            return string.Empty;
        }

        var timeSpan = remainingTime.Value;
        if (timeSpan.TotalDays > 1.0)
        {
            return "Mais de um dia";
        }

        if (timeSpan.TotalDays == 1.0)
        {
            return "1 dia";
        }

        if (timeSpan.TotalHours >= 2.0 && timeSpan.TotalHours <= 24.0)
        {
            return timeSpan.Hours + " horas";
        }

        if (timeSpan.TotalHours >= 1.0 && timeSpan.TotalHours < 2.0)
        {
            return "1 hora";
        }

        if (timeSpan.TotalMinutes > 1.0)
        {
            return timeSpan.Minutes + " minutos";
        }

        if (timeSpan.TotalMinutes >= 1.0)
        {
            return "1 minuto";
        }

        return string.Empty;
    }
}
