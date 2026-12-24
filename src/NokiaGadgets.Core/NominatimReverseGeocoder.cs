using System.Globalization;
using System.Net.Http;
using System.Net.Http.Headers;

namespace NokiaGadgets.Core;

public sealed class NominatimReverseGeocoder : IReverseGeocoder
{
    private readonly HttpClient _http;

    public NominatimReverseGeocoder(HttpClient? httpClient = null)
    {
        _http = httpClient ?? new HttpClient();
        if (_http.DefaultRequestHeaders.UserAgent.Count == 0)
        {
            _http.DefaultRequestHeaders.UserAgent.ParseAdd("NokiaGadgets/1.0 (location preview; contact=local)");
        }

        if (_http.DefaultRequestHeaders.Accept.Count == 0)
        {
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        }
    }

    public async Task<string> ResolvePlaceNameAsync(LocationFix fix)
    {
        if (fix is null)
        {
            throw new ArgumentNullException(nameof(fix));
        }

        var url = "https://nominatim.openstreetmap.org/reverse"
            + "?format=json"
            + "&lat=" + fix.Latitude.ToString(CultureInfo.InvariantCulture)
            + "&lon=" + fix.Longitude.ToString(CultureInfo.InvariantCulture)
            + "&zoom=18"
            + "&addressdetails=1";
        using var response = await _http.GetAsync(url).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return string.Empty;
        }

        var json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
        return NominatimPlaceName.FromJson(json);
    }
}
