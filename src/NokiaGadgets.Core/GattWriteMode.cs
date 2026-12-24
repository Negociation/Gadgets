namespace NokiaGadgets.Core;

public static class GattWriteMode
{
    public static bool ShouldWriteWithoutResponse(
        bool requestedWithoutResponse,
        bool allowsWriteWithResponse,
        bool allowsWriteWithoutResponse)
    {
        if (!allowsWriteWithResponse && allowsWriteWithoutResponse)
        {
            return true;
        }

        return requestedWithoutResponse;
    }
}
