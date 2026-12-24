namespace NokiaGadgets.Core;

public static class SurfacePnpId
{
    public static readonly Guid CharacteristicUuid = Guid.Parse("00002A50-0000-1000-8000-00805F9B34FB");

    public static ushort? ProductIdFrom(byte[]? payload)
    {
        if (payload is null || payload.Length < 5)
        {
            return null;
        }

        return (ushort)(payload[3] | (payload[4] << 8));
    }
}
