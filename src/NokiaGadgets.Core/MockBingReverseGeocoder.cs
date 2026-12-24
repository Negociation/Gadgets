namespace NokiaGadgets.Core;

public sealed class MockBingReverseGeocoder : IReverseGeocoder
{
    public const string PlaceName = "Av. Paulista, Sao Paulo";

    public Task<string> ResolvePlaceNameAsync(LocationFix fix)
    {
        if (fix is null)
        {
            throw new ArgumentNullException(nameof(fix));
        }

        return Task.FromResult(PlaceName);
    }
}
