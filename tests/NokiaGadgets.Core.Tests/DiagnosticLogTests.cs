using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class DiagnosticLogTests
{
    [Fact]
    public void Write_appends_a_timestamped_source_line()
    {
        var log = new DiagnosticLog();
        log.Write("scan", "start modern=true");

        var text = log.Snapshot();
        Assert.Contains("scan start modern=true", text);
        Assert.Contains("T", text);
    }

    [Fact]
    public void Snapshot_keeps_every_written_line_in_order()
    {
        var log = new DiagnosticLog();
        log.Write("gatt", "attach 11:22:33:44:55:66");
        log.Write("rfcomm", "sdp miss 00009001");

        var text = log.Snapshot();
        var gatt = text.IndexOf("gatt attach", StringComparison.Ordinal);
        var rfcomm = text.IndexOf("rfcomm sdp miss", StringComparison.Ordinal);
        Assert.True(gatt >= 0 && rfcomm > gatt);
    }

    [Fact]
    public void Clear_empties_the_saved_text()
    {
        var log = new DiagnosticLog();
        log.Write("scan", "start");
        log.Clear();
        Assert.Equal(string.Empty, log.Snapshot());
    }

    [Fact]
    public void Bytes_formats_a_payload_as_uppercase_hex()
    {
        Assert.Equal("04 0C 00 64", DiagnosticLog.FormatBytes(new byte[] { 0x04, 0x0C, 0x00, 0x64 }));
        Assert.Equal("<empty>", DiagnosticLog.FormatBytes(Array.Empty<byte>()));
        Assert.Equal("<null>", DiagnosticLog.FormatBytes(null));
    }

    [Fact]
    public void Write_drops_the_oldest_text_when_the_buffer_is_full()
    {
        var log = new DiagnosticLog(maxCharacters: 80);
        log.Write("a", "first-line-that-should-disappear");
        log.Write("b", "second-line-that-must-remain-visible");

        var text = log.Snapshot();
        Assert.DoesNotContain("first-line-that-should-disappear", text);
        Assert.Contains("second-line-that-must-remain-visible", text);
    }
}
