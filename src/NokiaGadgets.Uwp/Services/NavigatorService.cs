using System;
using System.Collections.Generic;
using NokiaGadgets.Uwp.Views;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Services
{
    public sealed class NavigatorService : INavigator, IBackNavigator
    {
        private Frame _rootFrame;
        private Frame _shellFrame;
        private readonly NokiaGadgets.Core.LocalBackStack _backStack = new NokiaGadgets.Core.LocalBackStack();
        private readonly List<IDisposable> _pageBackHandlers = new List<IDisposable>();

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
            var next = frame as Frame;
            if (!ReferenceEquals(_rootFrame, next))
            {
                if (_rootFrame != null)
                {
                    _rootFrame.Navigated -= Frame_Navigated;
                }

                _rootFrame = next;
                if (_rootFrame != null)
                {
                    _rootFrame.Navigated += Frame_Navigated;
                }
            }

            RebuildBackStack();
        }

        public void AttachShellFrame(object frame)
        {
            var next = frame as Frame;
            if (!ReferenceEquals(_shellFrame, next))
            {
                if (_shellFrame != null)
                {
                    _shellFrame.Navigated -= Frame_Navigated;
                }

                _shellFrame = next;
                if (_shellFrame != null)
                {
                    _shellFrame.Navigated += Frame_Navigated;
                }
            }

            RebuildBackStack();
        }

        public bool TryGoBack()
        {
            // Internal sections change without a Frame navigation, so refresh before dispatching.
            RebuildBackStack();
            return _backStack.TryHandle();
        }

        private void Frame_Navigated(object sender, Windows.UI.Xaml.Navigation.NavigationEventArgs e)
        {
            RebuildBackStack();
        }

        private void RebuildBackStack()
        {
            foreach (var handler in _pageBackHandlers)
            {
                handler.Dispose();
            }

            _pageBackHandlers.Clear();
            if (_rootFrame == null)
            {
                return;
            }

            var root = _rootFrame.Content;
            if (root is DeviceWizardPage wizard)
            {
                PushBack(() => wizard.TryHandleBack());
                PushBack(TryClosePopup);
                return;
            }

            if (root is PreWizardPage preWizard)
            {
                PushBack(() =>
                {
                    preWizard.ViewModel.Cancel();
                    NavigateAndClear(NokiaGadgets.Core.RootShellNavigation.AfterLeavingWizard());
                    return true;
                });
                PushBack(TryClosePopup);
                return;
            }

            if (root is ShellPage shell)
            {
                PushShellBack(shell);
                return;
            }

            if (CanGoBack)
            {
                PushBack(() =>
                {
                    if (!CanGoBack)
                    {
                        return false;
                    }

                    GoBack();
                    return true;
                });
            }
        }

        private void PushShellBack(ShellPage shell)
        {
            if (_shellFrame == null || _shellFrame.Content == null)
            {
                return;
            }

            if (CanGoBackInShell)
            {
                PushBack(() =>
                {
                    if (!CanGoBackInShell)
                    {
                        return false;
                    }

                    GoBackInShell();
                    return true;
                });
            }
            else if (!(_shellFrame.Content is DevicesPage))
            {
                PushBack(() =>
                {
                    shell.ShowDevices();
                    return true;
                });
            }

            if (_shellFrame.Content is DeviceDetailPage detail && detail.IsShowingSection)
            {
                PushBack(() => detail.TryHandleBack());
            }

            PushBack(() => shell.TryCloseNavigationPane());
            PushBack(TryClosePopup);
        }

        private void PushBack(Func<bool> handler)
        {
            _pageBackHandlers.Add(_backStack.Push(handler));
        }

        private static bool TryClosePopup()
        {
            var window = Windows.UI.Xaml.Window.Current;
            if (window == null)
            {
                return false;
            }

            var popups = Windows.UI.Xaml.Media.VisualTreeHelper.GetOpenPopups(window);
            for (var index = popups.Count - 1; index >= 0; index--)
            {
                var popup = popups[index];
                if (popup.Child is ContentDialog dialog)
                {
                    dialog.Hide();
                    return true;
                }

                if (popup.IsLightDismissEnabled)
                {
                    popup.IsOpen = false;
                    return true;
                }
            }

            return false;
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
