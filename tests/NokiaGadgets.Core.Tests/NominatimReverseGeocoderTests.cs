using System.Net;
using System.Net.Http;
using System.Text;
using NokiaGadgets.Core;

namespace NokiaGadgets.Core.Tests;

public sealed class NominatimReverseGeocoderTests
{
    [Fact]
    public async Task Calls_nominatim_reverse_and_returns_the_parsed_place_name()
    {
        var handler = new StubHandler((request, _) =>
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Contains("nominatim.openstreetmap.org/reverse", request.RequestUri!.AbsoluteUri);
            Assert.Contains("lat=-23.5614", request.RequestUri.Query);
            Assert.Contains("lon=-46.6559", request.RequestUri.Query);
            Assert.False(string.IsNullOrWhiteSpace(request.Headers.UserAgent.ToString()));

            var body = """
                {
                  "display_name": "Avenida Paulista, Sao Paulo, Brazil",
                  "address": { "road": "Avenida Paulista", "city": "Sao Paulo" }
                }
                """;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(body, Encoding.UTF8, "application/json")
            });
        });

        var geocoder = new NominatimReverseGeocoder(new HttpClient(handler));
        var place = await geocoder.ResolvePlaceNameAsync(new LocationFix(-23.5614, -46.6559));

        Assert.Equal("Avenida Paulista, Sao Paulo", place);
    }

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _handler;

        public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return _handler(request, cancellationToken);
        }
    }
}
