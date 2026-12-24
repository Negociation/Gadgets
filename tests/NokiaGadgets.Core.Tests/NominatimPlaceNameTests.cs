using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NominatimPlaceNameTests
{
    [Fact]
    public void Prefers_a_short_road_and_city_label_from_the_address()
    {
        var json = """
            {
              "display_name": "Avenida Paulista, Bela Vista, Sao Paulo, Regiao Imediata de Sao Paulo, Brazil",
              "address": {
                "road": "Avenida Paulista",
                "suburb": "Bela Vista",
                "city": "Sao Paulo",
                "country": "Brazil"
              }
            }
            """;

        Assert.Equal("Avenida Paulista, Sao Paulo", NominatimPlaceName.FromJson(json));
    }

    [Fact]
    public void Falls_back_to_display_name_when_address_parts_are_missing()
    {
        var json = """
            {
              "display_name": "Parque Ibirapuera, Sao Paulo, Brazil"
            }
            """;

        Assert.Equal("Parque Ibirapuera, Sao Paulo, Brazil", NominatimPlaceName.FromJson(json));
    }
}
