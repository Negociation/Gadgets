using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class QuietZonePolicyTests
{
    [Fact]
    public void Quiet_zone_silences_only_when_enabled_and_the_pc_is_on_a_marked_network()
    {
        Assert.True(QuietZonePolicy.ShouldSilence(
            quietZoneEnabled: true,
            currentSsid: "Casa",
            markedSsids: new[] { "Casa", "Escritorio" }));
        Assert.False(QuietZonePolicy.ShouldSilence(
            quietZoneEnabled: false,
            currentSsid: "Casa",
            markedSsids: new[] { "Casa" }));
        Assert.False(QuietZonePolicy.ShouldSilence(
            quietZoneEnabled: true,
            currentSsid: "Cafe",
            markedSsids: new[] { "Casa" }));
        Assert.False(QuietZonePolicy.ShouldSilence(
            quietZoneEnabled: true,
            currentSsid: null,
            markedSsids: new[] { "Casa" }));
        Assert.False(QuietZonePolicy.ShouldSilence(
            quietZoneEnabled: true,
            currentSsid: "Casa",
            markedSsids: Array.Empty<string>()));
    }

    [Fact]
    public void Marked_ssid_match_ignores_case()
    {
        Assert.True(QuietZonePolicy.ShouldSilence(
            quietZoneEnabled: true,
            currentSsid: "casa",
            markedSsids: new[] { "Casa" }));
    }

    [Fact]
    public void Network_list_roundtrip_keeps_unique_ssids()
    {
        var encoded = QuietZoneNetworkList.Encode(new[] { "Casa", "casa", "  ", "Escritorio" });
        var decoded = QuietZoneNetworkList.Decode(encoded);

        Assert.Equal(new[] { "Casa", "Escritorio" }, decoded);
        Assert.True(QuietZoneNetworkList.Contains(decoded, "CASA"));
    }

    [Fact]
    public void Store_payload_keeps_networks_per_tag()
    {
        var encoded = QuietZoneStoreCodec.Encode(new Dictionary<string, IReadOnlyList<string>>(StringComparer.OrdinalIgnoreCase)
        {
            ["90:59:AF:15:11:BF"] = new[] { "Casa" },
            ["AA:BB:CC:DD:EE:FF"] = new[] { "Escritorio", "Loja" }
        });

        var decoded = QuietZoneStoreCodec.Decode(encoded);

        Assert.Equal(new[] { "Casa" }, decoded["90:59:AF:15:11:BF"]);
        Assert.Equal(new[] { "Escritorio", "Loja" }, decoded["AA:BB:CC:DD:EE:FF"]);
    }
}
