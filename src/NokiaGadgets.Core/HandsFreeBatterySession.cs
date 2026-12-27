using System.Globalization;
using System.Text;

namespace NokiaGadgets.Core;

// Answers only the Hands-Free initialization needed for a headset to report its battery.
public sealed class HandsFreeBatterySession
{
    private const int HandsFreeIndicatorsFeature = 1024;
    private const int MaximumBufferLength = 2048;
    private const int AppleBatteryKey = 1;
    private const int AppleMaximumBattery = 9;
    private const int AppleBatteryStep = 10;
    private const string BatteryIndicator = "2";
    private const string Ok = "OK";
    private const string Error = "ERROR";

    private readonly StringBuilder _buffer = new();

    public int? BatteryPercent { get; private set; }
    public bool ShouldStop { get; private set; }

    public IReadOnlyList<string> Receive(byte[] data)
    {
        var responses = new List<string>();
        if (data == null)
        {
            return responses;
        }

        foreach (var value in data)
        {
            var character = (char)value;
            if (character == '\r' || character == '\n')
            {
                var command = _buffer.ToString().Trim();
                _buffer.Clear();
                if (command.Length > 0 && !ShouldStop)
                {
                    foreach (var response in Handle(command))
                    {
                        responses.Add("\r\n" + response + "\r\n");
                    }
                }

                continue;
            }

            if (_buffer.Length >= MaximumBufferLength)
            {
                ShouldStop = true;
                return responses;
            }

            _buffer.Append(character);
        }

        return responses;
    }

    private string[] Handle(string raw)
    {
        var command = raw.ToUpperInvariant();
        if (command == "ATA" || command == "AT+BLDN" || command == "AT+CHUP"
            || command.StartsWith("ATD", StringComparison.Ordinal)
            || command.StartsWith("AT+CHLD=", StringComparison.Ordinal)
            || command.StartsWith("AT+BVRA=1", StringComparison.Ordinal))
        {
            ShouldStop = true;
            return Array.Empty<string>();
        }

        if (command.StartsWith("AT+BRSF=", StringComparison.Ordinal))
        {
            return new[] { "+BRSF: " + HandsFreeIndicatorsFeature.ToString(CultureInfo.InvariantCulture), Ok };
        }

        switch (command)
        {
            case "AT+CIND=?":
                return new[]
                {
                    "+CIND: (\"service\",(0,1)),(\"call\",(0,1)),(\"callsetup\",(0-3)),(\"callheld\",(0-2)),"
                    + "(\"signal\",(0-5)),(\"roam\",(0,1)),(\"battchg\",(0-5))",
                    Ok
                };
            case "AT+CIND?":
                return new[] { "+CIND: 1,0,0,0,5,0,5", Ok };
            case "AT+CHLD=?":
                return new[] { "+CHLD: (0,1,2)", Ok };
            case "AT+BIND=?":
                return new[] { "+BIND: (2)", Ok };
            case "AT+BIND?":
                return new[] { "+BIND: 2,1", Ok };
        }

        if (command.StartsWith("AT+XAPL=", StringComparison.Ordinal))
        {
            return new[] { "+XAPL=iPhone,2", Ok };
        }

        if (command.StartsWith("AT+IPHONEACCEV=", StringComparison.Ordinal))
        {
            return new[] { ReadAppleBattery(command.Substring("AT+IPHONEACCEV=".Length)) ? Ok : Error };
        }

        if (command.StartsWith("AT+BIEV=", StringComparison.Ordinal))
        {
            var parts = command.Substring("AT+BIEV=".Length).Split(',');
            if (parts.Length != 2 || !TryNumber(parts[1], out var value) || value > 100)
            {
                return new[] { Error };
            }

            if (parts[0].Trim() == BatteryIndicator)
            {
                BatteryPercent = value;
            }

            return new[] { Ok };
        }

        if (command.StartsWith("AT+CMER=", StringComparison.Ordinal)
            || command.StartsWith("AT+BIND=", StringComparison.Ordinal)
            || command.StartsWith("AT+CMEE=", StringComparison.Ordinal)
            || command.StartsWith("AT+BIA=", StringComparison.Ordinal)
            || command.StartsWith("AT+CLIP=", StringComparison.Ordinal)
            || command.StartsWith("AT+CCWA=", StringComparison.Ordinal)
            || command.StartsWith("AT+VGS=", StringComparison.Ordinal)
            || command.StartsWith("AT+VGM=", StringComparison.Ordinal))
        {
            return new[] { Ok };
        }

        return new[] { Error };
    }

    private bool ReadAppleBattery(string arguments)
    {
        var parts = arguments.Split(',');
        if (!TryNumber(parts[0], out var count) || count <= 0 || parts.Length != 1 + count * 2)
        {
            return false;
        }

        int? battery = null;
        for (var index = 1; index < parts.Length; index += 2)
        {
            if (!TryNumber(parts[index], out var key) || !TryNumber(parts[index + 1], out var value))
            {
                return false;
            }

            if (key != AppleBatteryKey)
            {
                continue;
            }

            if (value > AppleMaximumBattery)
            {
                return false;
            }

            battery = (value + 1) * AppleBatteryStep;
        }

        if (battery.HasValue)
        {
            BatteryPercent = battery;
        }

        return true;
    }

    private static bool TryNumber(string text, out int value)
    {
        return int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out value);
    }
}
