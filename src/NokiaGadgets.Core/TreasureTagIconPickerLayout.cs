namespace NokiaGadgets.Core;

public static class TreasureTagIconPickerLayout
{
    public const int Columns = 4;

    public const double ButtonMargin = 4;

    public const double MaxButtonSide = 150;

    public static double ButtonSide(double gridWidth)
    {
        return ButtonSide(gridWidth, 0, Columns);
    }

    public static double ButtonSide(double gridWidth, double gridHeight, int itemCount)
    {
        if (gridWidth <= 0)
        {
            return 0;
        }

        var byWidth = CellSide(gridWidth / Columns);
        if (gridHeight <= 0 || itemCount <= 0)
        {
            return byWidth;
        }

        var rows = (itemCount + Columns - 1) / Columns;
        var byHeight = CellSide(gridHeight / rows);
        var side = byWidth < byHeight ? byWidth : byHeight;
        return side > MaxButtonSide ? MaxButtonSide : side;
    }

    private static double CellSide(double cellSize)
    {
        var side = cellSize - (ButtonMargin * 2);
        if (side < 0)
        {
            return 0;
        }

        return side > MaxButtonSide ? MaxButtonSide : side;
    }
}
