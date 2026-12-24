using NokiaGadgets.Core;
using NokiaGadgets.Domain;

namespace NokiaGadgets.Core.Tests;

public sealed class NokiaNfcUriParserTests
{
    [Fact]
    public void Dt910_tag_uri_yields_product_and_serial()
    {
        var tag = NokiaNfcUriParser.Parse("nokia-accessories:s?p=dt910;sn=067709624219");

        Assert.NotNull(tag);
        Assert.Equal("dt910", tag!.ProductCode);
        Assert.Equal("067709624219", tag.SerialNumber);
        Assert.Equal(AccessoryKind.Dt910, tag.Kind);
        Assert.Equal("NFC:067709624219", tag.DeviceId);
        Assert.Equal("Nokia DT-910", tag.DeviceName);
    }

    [Fact]
    public void Parser_accepts_the_misspelled_accessories_scheme_from_user_tags()
    {
        var tag = NokiaNfcUriParser.Parse("nokia-acessories:s?p=dt910;sn=000000000910");

        Assert.NotNull(tag);
        Assert.Equal(AccessoryKind.Dt910, tag!.Kind);
        Assert.Equal("000000000910", tag.SerialNumber);
    }

    [Fact]
    public void Unrelated_uri_is_ignored()
    {
        Assert.Null(NokiaNfcUriParser.Parse("https://example.com"));
        Assert.Null(NokiaNfcUriParser.Parse("nokia-accessories:s?p=dt910"));
        Assert.Null(NokiaNfcUriParser.Parse(null));
    }

    [Fact]
    public void Fake_dt910_uri_is_stable_for_pcs_without_nfc()
    {
        Assert.Equal(
            "nokia-accessories:s?p=dt910;sn=000000000910",
            NokiaNfcUriParser.FakeDt910Uri);
        Assert.Equal("000000000910", NokiaNfcUriParser.Parse(NokiaNfcUriParser.FakeDt910Uri)!.SerialNumber);
    }
}
