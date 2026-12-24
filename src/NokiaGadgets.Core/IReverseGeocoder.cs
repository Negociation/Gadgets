namespace NokiaGadgets.Core;

public interface IReverseGeocoder
{
    Task<string> ResolvePlaceNameAsync(LocationFix fix);
}
