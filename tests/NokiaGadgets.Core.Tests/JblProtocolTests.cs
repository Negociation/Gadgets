using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class JblProtocolTests
{
    [Fact]
    public void Request_info_is_the_portable_aa_frame()
    {
        Assert.Equal(new byte[] { 0xAA, 0x11, 0x00 }, JblAaFrame.Encode(0x11, Array.Empty<byte>()));
    }

    [Fact]
    public void Flip7_eq_read_uses_a_two_byte_length()
    {
        Assert.Equal(new byte[] { 0xAA, 0x98, 0x00, 0x00 }, JblPortableEq.ReadRequest(JblEqFamily.LegacyParametric));
    }

    [Fact]
    public void Charge5_simple_eq_write_uses_signed_bass_mid_treble()
    {
        var frame = JblPortableEq.WriteSimple(1, 0, -1);

        Assert.Equal(new byte[] { 0xAA, 0x6E, 0x08, 0xC1, 0x03, 0x01, 0x01, 0x02, 0x00, 0x03, 0xFF }, frame);
    }

    [Fact]
    public void Charge5_simple_eq_reply_keeps_the_custom_curve()
    {
        var payload = new byte[]
        {
            0x02, 0x01,
            0x01, 0x03, 0x01, 0x00, 0x02, 0x00, 0x03, 0x00,
            0xC1, 0x03, 0x01, 0x02, 0x02, 0xFF, 0x03, 0x01
        };

        var snapshot = JblPortableEq.ParseSimple(payload);

        Assert.NotNull(snapshot);
        Assert.Equal(new[] { 2f, -1f, 1f }, snapshot!.Gains);
    }

    [Fact]
    public void PartyBox_custom_eq_write_maps_minus_two_to_plus_two()
    {
        var frame = JblPartyBoxProtocol.WriteSimpleEq(enabled: true, bass: 0, mid: 1, treble: -2);

        Assert.Equal(new byte[] { 0xAA, 0x93, 0x06, 0x00, 0xC1, 0x01, 0x02, 0x01, 0x04 }, frame);
    }

    [Fact]
    public void PartyBox_eq_reply_from_the_protocol_notes_maps_band_bytes()
    {
        var snapshot = JblPartyBoxProtocol.ParseSimpleEq(new byte[] { 0x00, 0xC1, 0x01, 0x00, 0x02, 0x02 });

        Assert.NotNull(snapshot);
        Assert.Equal(new[] { 2f, 0f, 0f }, snapshot!.Gains);
    }

    [Fact]
    public void Portable_info_tokens_read_battery_serial_and_firmware()
    {
        var payload = Concat(
            new byte[] { 0x00, 0xC1, 0x0C },
            System.Text.Encoding.UTF8.GetBytes("JBL Charge 5"),
            new byte[] { 0x42, 0x20, 0x40, 0x44, 0x94, 0xC2, 0x04 },
            System.Text.Encoding.UTF8.GetBytes("SN01"),
            new byte[] { 0x4D, 0x00, 0x08, 0x09, 0x00 });

        var info = JblPortableInfo.Parse(payload);

        Assert.Equal("JBL Charge 5", info.Name);
        Assert.Equal((ushort)0x2040, info.ProductId);
        Assert.Equal(20, info.BatteryPercent);
        Assert.True(info.IsCharging);
        Assert.Equal("SN01", info.Serial);
        Assert.Equal("0.8.9.0", info.Firmware);
    }

    [Fact]
    public void Headphones_device_info_reads_the_fixed_harman_layout()
    {
        var payload = new byte[16 + 2 + 1 + 1 + 6 + 3];
        System.Text.Encoding.UTF8.GetBytes("Tune 720BT").CopyTo(payload, 0);
        payload[16] = 0xB4;
        payload[17] = 0x20;
        payload[19] = 0xD0;
        payload[26] = 1;
        payload[27] = 2;
        payload[28] = 3;

        var info = JblHeadphonesProtocol.ParseDeviceInfo(payload);

        Assert.Equal("Tune 720BT", info.Name);
        Assert.Equal((ushort)0x20B4, info.ProductId);
        Assert.Equal(80, info.BatteryPercent);
        Assert.True(info.IsCharging);
        Assert.Equal("1.2.3", info.Firmware);
    }

    [Fact]
    public void Headphones_noise_control_frames_match_the_recorded_tune_flex_writes()
    {
        Assert.Equal(new byte[] { 0xAA, 0x91, 0x07, 0x10, 0x01, 0x01, 0x02, 0x00, 0x03, 0x00 }, JblHeadphonesProtocol.SetNoiseCancelling());
        Assert.Equal(new byte[] { 0xAA, 0x91, 0x07, 0x10, 0x01, 0x00, 0x02, 0x01, 0x03, 0x00 }, JblHeadphonesProtocol.SetAmbientAware());
        Assert.Equal(new byte[] { 0xAA, 0x91, 0x07, 0x10, 0x01, 0x00, 0x02, 0x00, 0x03, 0x01 }, JblHeadphonesProtocol.SetTalkThru());
        Assert.Equal(new byte[] { 0xAA, 0x91, 0x01, 0x13 }, JblHeadphonesProtocol.SetNoiseOff());
    }

    [Fact]
    public void Equalizer_graph_stays_within_the_surface_advanced_width()
    {
        Assert.Equal(800, JblEqGraph.MaxGraphWidth);
        var points = JblEqGraph.Sample(JblEqFamily.LegacySimple, new[] { 6f, 0f, -6f });
        Assert.True(points.Count >= 16);
        Assert.All(points, point =>
        {
            Assert.InRange(point.X, 0, 1);
            Assert.InRange(point.Y, 0, 1);
        });
    }

    [Fact]
    public void Charge5_resolves_as_a_portable_speaker_with_the_jbl_wordmark()
    {
        var profile = NokiaAccessoryCatalog.Resolve("JBL Charge 5");

        Assert.Equal(AccessoryKind.JblPortable, profile.Kind);
        Assert.Equal("jbl", profile.IconKey);
        Assert.Contains(profile.GattServices, item => item.Uuid == JblUuids.ControlService);
    }

    [Fact]
    public void PartyBox_resolves_as_its_own_kind()
    {
        var profile = NokiaAccessoryCatalog.Resolve("JBL PartyBox 310");

        Assert.Equal(AccessoryKind.JblPartyBox, profile.Kind);
        Assert.Equal("jbl", profile.IconKey);
    }

    [Theory]
    [InlineData("JBL Tune 720BT")]
    [InlineData("JBL LIVE460NC")]
    [InlineData("JBL TUNE FLEX")]
    [InlineData("JBL RFL FLOW PRO")]
    [InlineData("JBL Tour Pro 3")]
    public void Jbl_headphones_from_the_PairFree_table_resolve_as_headphones(string name)
    {
        var profile = NokiaAccessoryCatalog.Resolve(name);

        Assert.Equal(AccessoryKind.JblHeadphones, profile.Kind);
        Assert.Equal("jbl", profile.IconKey);
    }

    [Theory]
    [InlineData("JBL PartyBox Ultimate")]
    [InlineData("PartyBox 720")]
    [InlineData("PartyBox Encore Essential 2")]
    [InlineData("PartyBox On-The-Go 2")]
    public void PartyBox_models_from_the_protocol_table_resolve_as_PartyBox(string name)
    {
        var profile = NokiaAccessoryCatalog.Resolve(name);

        Assert.Equal(AccessoryKind.JblPartyBox, profile.Kind);
        Assert.Equal("jbl", profile.IconKey);
    }

    [Theory]
    [InlineData("JBL Charge 6")]
    [InlineData("JBL Flip Essential 3 SE")]
    [InlineData("JBL Go 4 Duo (L)")]
    public void Portable_models_from_JBLControl_resolve_as_portable_speakers(string name)
    {
        var profile = NokiaAccessoryCatalog.Resolve(name);

        Assert.Equal(AccessoryKind.JblPortable, profile.Kind);
        Assert.Equal("jbl", profile.IconKey);
    }

    [Theory]
    [InlineData("WH-1000XM5", "sony")]
    [InlineData("ULT WEAR", "sony")]
    [InlineData("Galaxy Buds3 Pro", "samsung")]
    [InlineData("Galaxy Buds Live", "samsung")]
    [InlineData("Liberty 4 NC", "soundcore")]
    [InlineData("QuietComfort 35", "bose")]
    [InlineData("FreeBuds Pro 3", "huawei")]
    [InlineData("AirPods Pro 2 (USB-C)", "apple")]
    [InlineData("Beats Fit Pro", "beats")]
    [InlineData("Redmi Buds 6 Pro", "redmi")]
    [InlineData("Cambridge Audio Melomania M100", "cambridge")]
    [InlineData("Yandex Drops", "yandex")]
    [InlineData("KZ AZ09", "kz")]
    [InlineData("HUAWEI Eyewear 2", "huawei")]
    public void PairFree_models_resolve_with_the_brand_icon_key(string name, string iconKey)
    {
        var profile = NokiaAccessoryCatalog.Resolve(name);

        Assert.Equal(AccessoryKind.PairFreeHeadset, profile.Kind);
        Assert.Equal(iconKey, profile.IconKey);
    }

    [Fact]
    public void PairFree_catalog_covers_every_listed_brand()
    {
        Assert.True(PairFreeDeviceCatalog.ModelCount >= 1200);
        Assert.DoesNotContain(PairFreeDeviceCatalog.All, item => item.Name.Contains(':'));
        Assert.Equal(
            new[]
            {
                "1more", "apple", "baseus", "beats", "beyerdynamic", "bose", "cambridge", "cmf",
                "dell", "earfun", "fairphone", "google", "honor", "huawei", "jabra", "kz",
                "moondrop", "motorola", "nothing", "oneplus", "oppo", "poco", "qcy", "realme",
                "redmi", "samsung", "sennheiser", "skullcandy", "sony", "soundcore", "soundpeats",
                "teufel", "tozo", "xiaomi", "yandex"
            }.OrderBy(item => item),
            PairFreeDeviceCatalog.BrandIconKeys.OrderBy(item => item));
    }

    [Fact]
    public void PairFree_status_is_read_only_info_not_an_editable_name()
    {
        var option = AccessoryPivotCatalog.For(AccessoryKind.PairFreeHeadset)
            .CustomizeOptions
            .Single(item => item.Id == "pairfree-status");

        Assert.Equal(CustomizeControlKind.Info, option.ControlKind);
    }

    [Fact]
    public void PartyBox_heartbeat_and_volume_match_the_protocol_notes()
    {
        Assert.Equal(new byte[] { 0xAA, 0xEA, 0x00 }, JblPartyBoxProtocol.Heartbeat);
        Assert.Equal(new byte[] { 0xAA, 0x43, 0x04, 0x00, 0x42, 0x01, 0x10 }, JblPartyBoxProtocol.SetVolume(16));
        Assert.Equal(new byte[] { 0xAA, 0x91, 0x01, 0x00 }, JblPartyBoxProtocol.RequestEq);
    }

    private static byte[] Concat(params byte[][] parts)
    {
        return parts.SelectMany(part => part).ToArray();
    }
}
