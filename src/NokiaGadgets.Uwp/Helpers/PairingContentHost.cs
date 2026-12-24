using NokiaGadgets.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Helpers
{
    internal static class PairingContentHost
    {
        public static void Apply(ScrollViewer viewport, Grid host)
        {
            if (viewport == null || host == null)
            {
                return;
            }

            host.MinHeight = viewport.ActualHeight;
            host.Padding = new Thickness(
                PairingContentLayout.HorizontalPadding,
                PairingContentLayout.MinVerticalMargin,
                PairingContentLayout.HorizontalPadding,
                PairingContentLayout.MinVerticalMargin);
        }
    }
}
