namespace NokiaGadgets.Core;

public interface ILocationFixSource
{
    Task<LocationFix?> GetCurrentAsync();
}
