using System;
using System.Collections.Generic;
using NokiaGadgets.Uwp.Views;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class NavigatorService : INavigator
    {
        private Frame _rootFrame;
        private Frame _shellFrame;

        private static readonly Dictionary<string, Type> RootRoutes =
            new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
            {
                { NavigationRoutes.AppShell, typeof(ShellPage) },
                { NavigationRoutes.PreWizard, typeof(PreWizardPage) },
                { NavigationRoutes.Wizard, typeof(DeviceWizardPage) }
            };

        private static readonly Dictionary<string, Type> ShellRoutes =
            new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase)
            {
                { NavigationRoutes.Devices, typeof(DevicesPage) },
                { NavigationRoutes.Settings, typeof(AboutPage) },
                { NavigationRoutes.Device, typeof(DeviceDetailPage) },
                { NavigationRoutes.AddDevice, typeof(AddDevicePage) },
                { NavigationRoutes.PairingError, typeof(PairingErrorPage) },
                { NavigationRoutes.PairingReset, typeof(PairingResetPage) },
                { NavigationRoutes.Debug, typeof(DebugPage) }
            };

        public bool CanGoBack
        {
            get { return _rootFrame != null && _rootFrame.CanGoBack; }
        }

        public bool CanGoBackInShell
        {
            get { return _shellFrame != null && _shellFrame.CanGoBack; }
        }

        public void AttachRootFrame(object frame)
        {
            _rootFrame = frame as Frame;
        }

        public void AttachShellFrame(object frame)
        {
            _shellFrame = frame as Frame;
        }

        public void Navigate(NokiaGadgets.Core.NavigationDestination destination, object parameter = null)
        {
            Navigate(RouteName(destination), parameter);
        }

        public void Navigate(string destination, object parameter = null)
        {
            NavigateCore(_rootFrame, RootRoutes, destination, parameter, false);
        }

        private static string RouteName(NokiaGadgets.Core.NavigationDestination destination)
        {
            switch (destination)
            {
                case NokiaGadgets.Core.NavigationDestination.AppShell:
                    return NavigationRoutes.AppShell;
                case NokiaGadgets.Core.NavigationDestination.PreWizard:
                    return NavigationRoutes.PreWizard;
                case NokiaGadgets.Core.NavigationDestination.Wizard:
                    return NavigationRoutes.Wizard;
                case NokiaGadgets.Core.NavigationDestination.Devices:
                    return NavigationRoutes.Devices;
                case NokiaGadgets.Core.NavigationDestination.Settings:
                    return NavigationRoutes.Settings;
                case NokiaGadgets.Core.NavigationDestination.Device:
                    return NavigationRoutes.Device;
                case NokiaGadgets.Core.NavigationDestination.AddDevice:
                    return NavigationRoutes.AddDevice;
                case NokiaGadgets.Core.NavigationDestination.PairingError:
                    return NavigationRoutes.PairingError;
                case NokiaGadgets.Core.NavigationDestination.PairingReset:
                    return NavigationRoutes.PairingReset;
                case NokiaGadgets.Core.NavigationDestination.Debug:
                    return NavigationRoutes.Debug;
                default:
                    throw new ArgumentOutOfRangeException(nameof(destination));
            }
        }

        public void NavigateAndClear(string destination, object parameter = null)
        {
            NavigateCore(_rootFrame, RootRoutes, destination, parameter, true);
        }

        public void NavigateAndClear(NokiaGadgets.Core.NavigationDestination destination, object parameter = null)
        {
            NavigateAndClear(RouteName(destination), parameter);
        }

        public void GoBack()
        {
            if (CanGoBack)
            {
                _rootFrame.GoBack();
            }
        }

        public void ClearBackStack()
        {
            ClearFrameBackStack(_rootFrame);
        }

        public void NavigateInShell(string destination, object parameter = null)
        {
            NavigateCore(_shellFrame, ShellRoutes, destination, parameter, false);
        }

        public void NavigateInShell(NokiaGadgets.Core.NavigationDestination destination, object parameter = null)
        {
            NavigateInShell(RouteName(destination), parameter);
        }

        public void NavigateInShellAndClear(string destination, object parameter = null)
        {
            NavigateCore(_shellFrame, ShellRoutes, destination, parameter, true);
        }

        public void NavigateInShellAndClear(NokiaGadgets.Core.NavigationDestination destination, object parameter = null)
        {
            NavigateInShellAndClear(RouteName(destination), parameter);
        }

        public void GoBackInShell()
        {
            if (CanGoBackInShell)
            {
                _shellFrame.GoBack();
            }
        }

        private static void NavigateCore(
            Frame frame,
            Dictionary<string, Type> routes,
            string destination,
            object parameter,
            bool clearStack)
        {
            if (frame == null)
            {
                throw new InvalidOperationException("Navigation frame is not ready for '" + destination + "'.");
            }

            Type pageType;
            if (!routes.TryGetValue(destination, out pageType))
            {
                throw new ArgumentException("Unknown route: '" + destination + "'");
            }

            if (frame.Content != null && frame.Content.GetType() == pageType && parameter == null)
            {
                if (clearStack)
                {
                    ClearFrameBackStack(frame);
                }

                return;
            }

            frame.Navigate(pageType, parameter);
            if (clearStack)
            {
                ClearFrameBackStack(frame);
            }
        }

        private static void ClearFrameBackStack(Frame frame)
        {
            if (frame == null)
            {
                return;
            }

            try
            {
                frame.BackStack.Clear();
                frame.ForwardStack.Clear();
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("NavigatorService.ClearFrameBackStack", exception);
            }
        }
    }
}
