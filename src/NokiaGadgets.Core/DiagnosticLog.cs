using System.Text;

namespace NokiaGadgets.Core;

public sealed class DiagnosticLog
{
    public const int DefaultMaxCharacters = 200_000;

    private readonly object _gate = new();
    private readonly StringBuilder _text = new();
    private readonly int _maxCharacters;

    public DiagnosticLog(int maxCharacters = DefaultMaxCharacters)
    {
        _maxCharacters = maxCharacters > 0 ? maxCharacters : DefaultMaxCharacters;
    }

    public event Action? Changed;

    public void Write(string source, string message)
    {
        WriteAndGetLine(source, message);
    }

    public string WriteAndGetLine(string source, string message)
    {
        var line = DateTime.UtcNow.ToString("o") + " " + (source ?? string.Empty) + " " + (message ?? string.Empty);
        lock (_gate)
        {
            if (_text.Length > 0)
            {
                _text.Append('\n');
            }

            _text.Append(line);
            TrimOverflow();
        }

        Changed?.Invoke();
        return line;
    }

    public string Snapshot()
    {
        lock (_gate)
        {
            return _text.ToString();
        }
    }

    public void Clear()
    {
        lock (_gate)
        {
            _text.Clear();
        }

        Changed?.Invoke();
    }

    public void Load(string? text)
    {
        lock (_gate)
        {
            _text.Clear();
            if (!string.IsNullOrEmpty(text))
            {
                _text.Append(text!.Replace("\r\n", "\n").TrimEnd('\n'));
                TrimOverflow();
            }
        }

        Changed?.Invoke();
    }

    public static string FormatBytes(byte[]? payload)
    {
        if (payload is null)
        {
            return "<null>";
        }

        if (payload.Length == 0)
        {
            return "<empty>";
        }

        var builder = new StringBuilder(payload.Length * 3);
        for (var index = 0; index < payload.Length; index++)
        {
            if (index > 0)
            {
                builder.Append(' ');
            }

            builder.Append(payload[index].ToString("X2"));
        }

        return builder.ToString();
    }

    private void TrimOverflow()
    {
        while (_text.Length > _maxCharacters)
        {
            var nextLine = IndexOfNewline();
            if (nextLine < 0)
            {
                _text.Remove(0, _text.Length - _maxCharacters);
                return;
            }

            _text.Remove(0, nextLine + 1);
        }
    }

    private int IndexOfNewline()
    {
        for (var index = 0; index < _text.Length; index++)
        {
            if (_text[index] == '\n')
            {
                return index;
            }
        }

        return -1;
    }
}
