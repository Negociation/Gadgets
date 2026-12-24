namespace NokiaGadgets.Core;

public sealed class JblEqSnapshot
{
    public JblEqSnapshot(byte activeCategory, float[] gains)
    {
        ActiveCategory = activeCategory;
        Gains = gains;
    }

    public byte ActiveCategory { get; }

    public float[] Gains { get; }
}
