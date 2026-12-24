namespace NokiaGadgets.Core;

public static class MyrskyBrightness
{
    public static IReadOnlyList<string> Labels { get; } = new[]
    {
        DeviceChoiceIds.Off,
        DeviceChoiceIds.Low,
        DeviceChoiceIds.Medium,
        DeviceChoiceIds.High
    };

    public static int LevelFromLabel(string? label)
    {
        var id = DeviceChoiceIds.Migrate(label);
        if (string.Equals(id, DeviceChoiceIds.Low, StringComparison.OrdinalIgnoreCase))
        {
            return 1;
        }

        if (string.Equals(id, DeviceChoiceIds.Medium, StringComparison.OrdinalIgnoreCase))
        {
            return 2;
        }

        if (string.Equals(id, DeviceChoiceIds.High, StringComparison.OrdinalIgnoreCase))
        {
            return 3;
        }

        return 0;
    }

    public static int ToSliderValue(int deviceLevel)
    {
        return deviceLevel switch
        {
            0 => 0,
            1 => 33,
            2 => 66,
            3 => 99,
            _ => 0
        };
    }

    public static int ToDeviceLevel(int sliderValue)
    {
        if (sliderValue >= 0 && sliderValue <= 16)
        {
            return 0;
        }

        if (sliderValue <= 50)
        {
            return 1;
        }

        if (sliderValue <= 83)
        {
            return 2;
        }

        if (sliderValue <= 100)
        {
            return 3;
        }

        return 0;
    }

    public static string LabelFor(int deviceLevel)
    {
        return deviceLevel switch
        {
            1 => "Baixo",
            2 => "Médio",
            3 => "Alto",
            _ => "Desligado"
        };
    }

    public static string LabelForSlider(int sliderValue)
    {
        return LabelFor(ToDeviceLevel(sliderValue));
    }
}
