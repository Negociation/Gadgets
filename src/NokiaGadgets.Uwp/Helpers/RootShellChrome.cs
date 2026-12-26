using System;
using System.Globalization;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;
using Windows.Foundation;
using Windows.Foundation.Metadata;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;

namespace NokiaGadgets.Uwp.Helpers
{
    internal static class RootShellChrome
    {
        public static void ApplyAppShellTitleBar()
        {
            ApplyTitleBarButtons(Colors.Transparent);
            HideMobileStatusBar();
        }

        public static async void HideMobileStatusBar()
        {
            if (DevicePlatform.IsDesktop
                || !ApiInformation.IsTypePresent("Windows.UI.ViewManagement.StatusBar"))
            {
                return;
            }

            try
            {
                var statusBarType = Type.GetType("Windows.UI.ViewManagement.StatusBar");
                if (statusBarType == null)
                {
                    return;
                }

                var getForCurrentView = statusBarType.GetMethod("GetForCurrentView");
                var statusBar = getForCurrentView == null ? null : getForCurrentView.Invoke(null, null);
                if (statusBar == null)
                {
                    return;
                }

                var hideAsync = statusBarType.GetMethod("HideAsync");
                var operation = hideAsync == null ? null : hideAsync.Invoke(statusBar, null) as IAsyncAction;
                if (operation != null)
                {
                    await operation;
                }
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("RootShellChrome.HideMobileStatusBar", exception);
            }
        }

        public static void ApplyPreWizard(Page page)
        {
            if (page == null)
            {
                return;
            }

            page.Background = new SolidColorBrush(Colors.Black);
            page.RequestedTheme = ElementTheme.Dark;
            ApplyTitleBarButtons(Colors.Black);
        }

        public static void ApplyWizard(Page page, string accentHex)
        {
            if (page == null)
            {
                return;
            }

            var accent = ParseAccent(accentHex);
            page.Background = new SolidColorBrush(accent);
            page.RequestedTheme = RelativeLuminance(accent) > 0.6 ? ElementTheme.Light : ElementTheme.Dark;
            ApplyTitleBarButtons(accent);
        }

        public static Color ParseAccent(string hex)
        {
            if (string.Equals(hex, DeviceWizardAccent.System, StringComparison.OrdinalIgnoreCase))
            {
                return new UISettings().GetColorValue(UIColorType.Accent);
            }

            var value = (hex ?? string.Empty).TrimStart('#');
            if (value.Length != 6)
            {
                return Color.FromArgb(255, 0, 120, 212);
            }

            byte red;
            byte green;
            byte blue;
            if (!byte.TryParse(value.Substring(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out red)
                || !byte.TryParse(value.Substring(2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out green)
                || !byte.TryParse(value.Substring(4, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out blue))
            {
                return Color.FromArgb(255, 0, 120, 212);
            }

            return Color.FromArgb(255, red, green, blue);
        }

        private static void ApplyTitleBarButtons(Color background)
        {
            var titleBar = ApplicationView.GetForCurrentView().TitleBar;
            var lightBackground = background.A > 0 && RelativeLuminance(background) > 0.6;
            var foreground = lightBackground ? Colors.Black : Colors.White;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
            titleBar.ButtonForegroundColor = foreground;
            titleBar.ButtonHoverBackgroundColor = lightBackground
                ? Color.FromArgb(40, 0, 0, 0)
                : Color.FromArgb(40, 255, 255, 255);
            titleBar.ButtonPressedBackgroundColor = lightBackground
                ? Color.FromArgb(70, 0, 0, 0)
                : Color.FromArgb(70, 255, 255, 255);
        }

        private static double RelativeLuminance(Color color)
        {
            return ((0.2126 * color.R) + (0.7152 * color.G) + (0.0722 * color.B)) / 255.0;
        }
    }
}
