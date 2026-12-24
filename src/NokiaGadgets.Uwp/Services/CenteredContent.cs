using NokiaGadgets.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Services
{
    public static class CenteredContent
    {
        public static void Apply(Page page, FrameworkElement column, double horizontalPadding)
        {
            if (page == null || column == null)
            {
                return;
            }

            var available = page.ActualWidth - horizontalPadding;
            column.Width = ContentLayout.ResolveWidth(available);
            column.HorizontalAlignment = horizontalPadding <= 0
                ? HorizontalAlignment.Stretch
                : HorizontalAlignment.Center;
        }
    }
}
