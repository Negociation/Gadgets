namespace NokiaGadgets.Core;

public sealed class SurfaceBatteryHealth
{
    public static readonly Guid CharacteristicUuid = Guid.Parse("00002A1B-0000-1000-8000-00805F9B34FB");

    private SurfaceBatteryHealth(byte? summary, ushort? cycleCount, sbyte? temperature, ushort? deepDischargeCount)
    {
        Summary = summary;
        CycleCount = cycleCount;
        Temperature = temperature;
        DeepDischargeCount = deepDischargeCount;
    }

    public byte? Summary { get; }

    public ushort? CycleCount { get; }

    public sbyte? Temperature { get; }

    public ushort? DeepDischargeCount { get; }

    public bool HasValue => Summary.HasValue || CycleCount.HasValue || Temperature.HasValue || DeepDischargeCount.HasValue;

    public static SurfaceBatteryHealth Parse(byte[]? payload)
    {
        if (payload is null || payload.Length < 1)
        {
            return new SurfaceBatteryHealth(null, null, null, null);
        }

        var flags = payload[0];
        var offset = 1;
        byte? summary = null;
        ushort? cycleCount = null;
        sbyte? temperature = null;
        ushort? deepDischarge = null;

        if ((flags & 0x01) != 0)
        {
            if (offset >= payload.Length)
            {
                return new SurfaceBatteryHealth(null, null, null, null);
            }

            summary = payload[offset];
            offset++;
        }

        if ((flags & 0x02) != 0)
        {
            if (offset + 1 >= payload.Length)
            {
                return new SurfaceBatteryHealth(null, null, null, null);
            }

            cycleCount = (ushort)(payload[offset] | (payload[offset + 1] << 8));
            offset += 2;
        }

        if ((flags & 0x04) != 0)
        {
            if (offset >= payload.Length)
            {
                return new SurfaceBatteryHealth(null, null, null, null);
            }

            temperature = (sbyte)payload[offset];
            offset++;
        }

        if ((flags & 0x08) != 0)
        {
            if (offset + 1 >= payload.Length)
            {
                return new SurfaceBatteryHealth(null, null, null, null);
            }

            deepDischarge = (ushort)(payload[offset] | (payload[offset + 1] << 8));
        }

        return new SurfaceBatteryHealth(summary, cycleCount, temperature, deepDischarge);
    }
}
