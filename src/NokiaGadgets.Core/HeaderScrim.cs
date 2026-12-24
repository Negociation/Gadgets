namespace NokiaGadgets.Core;

public readonly struct HeaderScrim
{
    public HeaderScrim(double holdOffset, byte holdAlpha, byte endAlpha)
    {
        HoldOffset = holdOffset;
        HoldAlpha = holdAlpha;
        EndAlpha = endAlpha;
    }

    public double HoldOffset { get; }

    public byte HoldAlpha { get; }

    public byte EndAlpha { get; }
}
