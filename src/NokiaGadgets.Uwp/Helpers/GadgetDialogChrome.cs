using System;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Services;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Helpers
{
    internal static class GadgetDialogChrome
    {
        public static void PrepareForShow(ContentDialog dialog)
        {
            if (dialog == null)
            {
                return;
            }

            dialog.FullSizeDesired = false;
            dialog.HorizontalAlignment = HorizontalAlignment.Center;
            dialog.VerticalAlignment = VerticalAlignment.Center;

            var isDesktop = DevicePlatform.IsDesktop;
            var hostWidth = ResolveHostWidth(isDesktop);
            dialog.Resources["ContentDialogMinWidth"] = DialogLayout.ResolveMinWidth(hostWidth, isDesktop);
            dialog.Resources["ContentDialogMaxWidth"] = DialogLayout.ResolveMaxWidth(hostWidth, isDesktop);
            if (!isDesktop && Application.Current.Resources["SettingsSurfaceBrush"] is Windows.UI.Xaml.Media.Brush surface)
            {
                dialog.Background = surface;
            }
        }

        private static double ResolveHostWidth(bool isDesktop)
        {
            try
            {
                if (!isDesktop)
                {
                    return ApplicationView.GetForCurrentView().VisibleBounds.Width;
                }
            }
            catch (Exception)
            {
            }

            try
            {
                return Window.Current != null ? Window.Current.Bounds.Width : 0;
            }
            catch (Exception)
            {
                return 0;
            }
        }
    }
}
