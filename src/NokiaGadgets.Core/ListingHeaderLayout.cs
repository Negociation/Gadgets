namespace NokiaGadgets.Core;

public static class ListingHeaderLayout
{
    public const string HeroTitle = "Todos os seus dispositivos Nokia e Microsoft em um só lugar";

    public const string HeroDescription =
        "Fones, carregadores e acessórios reunidos neste aplicativo, com conexão, bateria e uso de cada gadget.";

    public const string SectionTitle = "Seus Dispositivos";

    public const double CompactHeight = 208;

    public const double WideHeight = 280;

    public const double CompactTitleSize = 20;

    public const double WideTitleSize = 32;

    public const double CompactDescriptionSize = 12;

    public const double WideDescriptionSize = 14;

    public const double CompactCopyPadding = 24;

    public const double WideCopyPadding = 40;

    public const double CompactCopyMaxWidth = 280;

    public const double WideCopyMaxWidth = 540;

    public const double LeftAlignedCopyExtraWidth = 100;

    public const double SectionTopMargin = 16;

    public const double ExtendedSectionTopMargin = 32;

    public static double ResolveHeight(double windowWidth)
    {
        return UsesCompact(windowWidth) ? CompactHeight : WideHeight;
    }

    public static double ResolveTitleSize(double windowWidth)
    {
        return UsesCompact(windowWidth) ? CompactTitleSize : WideTitleSize;
    }

    public static double ResolveDescriptionSize(double windowWidth)
    {
        return UsesCompact(windowWidth) ? CompactDescriptionSize : WideDescriptionSize;
    }

    public static bool CentersCopy(double windowWidth)
    {
        return UsesCompact(windowWidth);
    }

    public static double ResolveCopyPadding(double windowWidth)
    {
        return UsesCompact(windowWidth) ? CompactCopyPadding : WideCopyPadding;
    }

    public static double ResolveSectionTopMargin(double windowWidth)
    {
        return ContentLayout.IsExtended(windowWidth) ? ExtendedSectionTopMargin : SectionTopMargin;
    }

    public static double ResolveCopyMaxWidth(double windowWidth)
    {
        return ResolveCopyMaxWidth(windowWidth, windowWidth);
    }

    public static double ResolveCopyMaxWidth(double windowWidth, double headerWidth)
    {
        if (UsesCompact(windowWidth))
        {
            if (windowWidth <= 0)
            {
                return CompactCopyMaxWidth;
            }

            return Math.Max(160, windowWidth - (CompactCopyPadding * 2));
        }

        var basis = headerWidth > 0 ? headerWidth : windowWidth;
        if (basis <= 0)
        {
            return WideCopyMaxWidth;
        }

        return Math.Min(WideCopyMaxWidth, Math.Max(220, basis * 0.5) + LeftAlignedCopyExtraWidth);
    }

    public static HeaderScrim ResolveScrim(double windowWidth, double headerWidth)
    {
        var basis = headerWidth > 0 ? headerWidth : windowWidth;
        if (UsesCompact(windowWidth) || (basis > 0 && basis < 560))
        {
            return new HeaderScrim(0.62, 0xE6, 0xC4);
        }

        if (basis < 900)
        {
            return new HeaderScrim(0.58, 0xD8, 0x40);
        }

        return new HeaderScrim(0.42, 0xC0, 0x00);
    }

    private static bool UsesCompact(double windowWidth)
    {
        return windowWidth > 0 && windowWidth < ShellLayout.PaneCloseBreakpoint;
    }
}
