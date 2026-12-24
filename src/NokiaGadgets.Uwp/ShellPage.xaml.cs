using System;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.UI.Xaml.Controls;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Controls;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;
using NokiaGadgets.Uwp.ViewModels;
using NokiaGadgets.Uwp.Views;
using Windows.ApplicationModel.Core;
using Windows.UI.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp
{
    public sealed partial class ShellPage : Page
    {
        private readonly INavigator _navigator;
        private readonly ShellViewModel _viewModel;
        private bool _isLoaded;
        private double _lastWindowWidth;
        private bool _focusSearchWhenPaneOpens;
        private bool _openPaneForSearchQueued;
        private bool _suppressNavSelection;

        public ShellPage()
        {
            _navigator = App.Services.GetRequiredService<INavigator>();
            _viewModel = App.Services.GetRequiredService<ShellViewModel>();
            InitializeComponent();
            NavigationCacheMode = NavigationCacheMode.Required;
            DataContext = _viewModel;
            ApplyShellCopy();
            ContentFrame.Navigated += ContentFrame_Navigated;
        }

        public ShellViewModel ViewModel => _viewModel;

        public string GadgetSearchQuery => _viewModel.SearchQuery;

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            _navigator.AttachShellFrame(ContentFrame);
            RootShellChrome.ApplyAppShellTitleBar();
            if (NavView.SelectedItem == null || IsSearchItem(NavView.SelectedItem))
            {
                _suppressNavSelection = true;
                NavView.SelectedItem = FindMenuItem("devices");
                _suppressNavSelection = false;
            }

            if (ContentFrame.Content == null)
            {
                _navigator.NavigateInShellAndClear(ShellLaunchNavigation.InitialContentRoute(
                    (e.Parameter as string) ?? App.PendingLaunchArguments));
            }

            OpenPendingLaunch();
        }

        public void CaptureNavigationState()
        {
            if (ContentFrame.Content is DeviceDetailPage detail)
            {
                NavigationStateStore.Save(NavigationRoutes.Device, detail.BluetoothAddress);
                return;
            }

            if (ContentFrame.Content is AboutPage)
            {
                NavigationStateStore.Save(NavigationRoutes.Settings, string.Empty);
                return;
            }

            NavigationStateStore.Save(NavigationRoutes.Devices, string.Empty);
        }

        public void OpenPendingLaunch()
        {
            var arguments = App.PendingLaunchArguments;
            if (string.IsNullOrWhiteSpace(arguments))
            {
                return;
            }

            if (!arguments.StartsWith("device=", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            App.PendingLaunchArguments = string.Empty;
            _viewModel.OpenDeviceFromLaunch(arguments);
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            Window.Current.SetTitleBar(TitleBarDragRegion);
            NavView.OpenPaneLength = ShellLayout.OpenPaneLength;
            UpdateTitleBarInset();
            CoreApplication.GetCurrentView().TitleBar.LayoutMetricsChanged += TitleBar_LayoutMetricsChanged;
            _isLoaded = true;
            ApplyPaneLayout();
            ApplySearchPlacement();
            UpdateBackButton();
            RootShellChrome.ApplyAppShellTitleBar();
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (_isLoaded)
            {
                ApplyPaneLayout();
                ApplySearchPlacement();
            }
        }

        private void TitleBar_LayoutMetricsChanged(CoreApplicationViewTitleBar sender, object args)
        {
            UpdateTitleBarInset();
        }

        private void UpdateTitleBarInset()
        {
            var titleBar = CoreApplication.GetCurrentView().TitleBar;
            AppTitleBar.Padding = new Thickness(8, 0, titleBar.SystemOverlayRightInset, 0);
        }

        private void NavView_SelectionChanged(Microsoft.UI.Xaml.Controls.NavigationView sender, Microsoft.UI.Xaml.Controls.NavigationViewSelectionChangedEventArgs args)
        {
            if (_suppressNavSelection)
            {
                return;
            }

            if (!(args.SelectedItem is Microsoft.UI.Xaml.Controls.NavigationViewItem item) || item.Tag == null)
            {
                return;
            }

            var tag = item.Tag.ToString();
            _viewModel.NavigateToSection(tag);

            if (tag == "search")
            {
                OpenSearchFromPane();
                return;
            }

            if (NavView.PaneDisplayMode == Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.LeftCompact
                || NavView.PaneDisplayMode == Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.LeftMinimal)
            {
                NavView.IsPaneOpen = false;
            }

            ApplySearchPlacement();
        }

        private void NavView_ItemInvoked(Microsoft.UI.Xaml.Controls.NavigationView sender, Microsoft.UI.Xaml.Controls.NavigationViewItemInvokedEventArgs args)
        {
            var item = args.InvokedItemContainer as Microsoft.UI.Xaml.Controls.NavigationViewItem;
            if (item != null && item.Tag != null && item.Tag.ToString() == "search")
            {
                OpenSearchFromPane();
            }
        }

        private void NavView_PaneOpened(Microsoft.UI.Xaml.Controls.NavigationView sender, object args)
        {
            ApplySearchPlacement();
            if (_focusSearchWhenPaneOpens)
            {
                _focusSearchWhenPaneOpens = false;
                FocusGadgetSearch();
            }
        }

        private void NavView_PaneClosed(Microsoft.UI.Xaml.Controls.NavigationView sender, object args)
        {
            ApplySearchPlacement();
        }

        private void ApplyShellCopy()
        {
            AppTitleText.Text = _viewModel.AppTitle;
            GadgetSearch.PlaceholderText = _viewModel.SearchPlaceholder;
            PaneSearchItem.Content = _viewModel.SearchPlaceholder;
            DevicesNavItem.Content = _viewModel.DevicesTitle;
            SettingsNavItem.Content = _viewModel.SettingsTitle;
        }

        private Microsoft.UI.Xaml.Controls.NavigationViewItem FindMenuItem(string tag)
        {
            var menuItem = FindMenuItem(NavView.MenuItems, tag);
            return menuItem ?? FindMenuItem(NavView.FooterMenuItems, tag);
        }

        private static Microsoft.UI.Xaml.Controls.NavigationViewItem FindMenuItem(
            System.Collections.Generic.IList<object> items,
            string tag)
        {
            if (items == null)
            {
                return null;
            }

            foreach (var entry in items)
            {
                var item = entry as Microsoft.UI.Xaml.Controls.NavigationViewItem;
                if (item != null && item.Tag != null && item.Tag.ToString() == tag)
                {
                    return item;
                }
            }

            return null;
        }

        private static bool IsSearchItem(object selectedItem)
        {
            var item = selectedItem as Microsoft.UI.Xaml.Controls.NavigationViewItem;
            return item != null && item.Tag != null && item.Tag.ToString() == "search";
        }

        private void OpenSearchFromPane()
        {
            _focusSearchWhenPaneOpens = true;
            if (!NavView.IsPaneOpen)
            {
                QueueOpenPaneForSearch();
                return;
            }

            _focusSearchWhenPaneOpens = false;
            ApplySearchPlacement();
            FocusGadgetSearch();
        }

        private void QueueOpenPaneForSearch()
        {
            if (_openPaneForSearchQueued)
            {
                return;
            }

            _openPaneForSearchQueued = true;
            _ = Dispatcher.RunAsync(CoreDispatcherPriority.Normal, OpenPaneForSearch);
        }

        private void OpenPaneForSearch()
        {
            _openPaneForSearchQueued = false;
            NavView.IsPaneOpen = true;
        }

        private void FocusGadgetSearch()
        {
            if (GadgetSearch == null)
            {
                return;
            }

            GadgetSearch.FocusQuery();
        }

        private void BackButton_Click(object sender, RoutedEventArgs e)
        {
            if (ContentFrame.Content is DeviceDetailPage detail && detail.TryHandleBack())
            {
                UpdateBackButton();
                return;
            }

            if (_navigator.CanGoBackInShell)
            {
                _navigator.GoBackInShell();
            }

            UpdateBackButton();
        }

        private void GadgetSearch_QueryChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput
                && args.Reason != AutoSuggestionBoxTextChangeReason.ProgrammaticChange)
            {
                return;
            }

            _viewModel.SearchQuery = GadgetSearch.QueryText;
            if (ContentFrame.Content is DevicesPage devices)
            {
                devices.ApplySearch(_viewModel.SearchQuery);
                return;
            }

            if (!string.IsNullOrWhiteSpace(_viewModel.SearchQuery))
            {
                NavView.SelectedItem = FindMenuItem("devices");
                _navigator.NavigateInShellAndClear(NavigationDestination.Devices);
            }
        }

        private void ContentFrame_Navigated(object sender, NavigationEventArgs e)
        {
            UpdateBackButton();
            if (e.Content is DevicesPage devices)
            {
                devices.ApplySearch(_viewModel.SearchQuery);
            }
        }

        private void ApplyPaneLayout()
        {
            var windowWidth = GetWindowWidth();
            if (windowWidth <= 0 || NavView == null)
            {
                return;
            }

            if (ShellLayout.UsesCompactPane(windowWidth))
            {
                NavView.PaneDisplayMode = Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.LeftCompact;
                if (_lastWindowWidth <= 0 || _lastWindowWidth >= ShellLayout.CompactPaneBreakpoint)
                {
                    NavView.IsPaneOpen = false;
                }
            }
            else
            {
                NavView.PaneDisplayMode = Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.Left;
                if (_lastWindowWidth < ShellLayout.CompactPaneBreakpoint)
                {
                    NavView.IsPaneOpen = true;
                }
            }

            _lastWindowWidth = windowWidth;
        }

        private void ApplySearchPlacement()
        {
            if (!_isLoaded || GadgetSearch == null || TitleBarSearchSlot == null || PaneSearchHost == null || ContentFrame == null || PaneSearchItem == null)
            {
                return;
            }

            var windowWidth = GetWindowWidth();
            var isPaneOpen = NavView != null && NavView.IsPaneOpen;
            var showPaneSearchIcon = ShellLayout.ShowsPaneSearchIcon(windowWidth, isPaneOpen);
            var showTitleBarSearchBox = ShellLayout.ShowsTitleBarSearchBox(windowWidth, isPaneOpen);
            var showPaneSearchBox = ShellLayout.ShowsPaneSearchBox(windowWidth, isPaneOpen);

            var searchHostInPane = showPaneSearchBox || showPaneSearchIcon;
            MoveSearchHost(searchHostInPane ? (Panel)PaneSearchHost : TitleBarSearchSlot);
            GadgetSearch.Width = searchHostInPane ? double.NaN : GadgetSearchBoxChrome.TitleBarWidth;
            GadgetSearch.HorizontalAlignment = searchHostInPane ? HorizontalAlignment.Stretch : HorizontalAlignment.Center;
            GadgetSearch.Margin = new Thickness(0);
            GadgetSearch.Visibility = showTitleBarSearchBox || showPaneSearchBox ? Visibility.Visible : Visibility.Collapsed;
            PaneSearchItem.Visibility = showPaneSearchIcon ? Visibility.Visible : Visibility.Collapsed;
            TitleBarSearchSlot.Visibility = showTitleBarSearchBox ? Visibility.Visible : Visibility.Collapsed;
            PaneSearchHost.Visibility = showPaneSearchBox ? Visibility.Visible : Visibility.Collapsed;
        }

        private double GetWindowWidth()
        {
            var windowWidth = ActualWidth;
            if (windowWidth <= 0 && Window.Current != null)
            {
                windowWidth = Window.Current.Bounds.Width;
            }

            return windowWidth;
        }

        private void MoveSearchHost(Panel target)
        {
            if (target == null || GadgetSearch.Parent == target)
            {
                return;
            }

            var current = GadgetSearch.Parent as Panel;
            if (current != null)
            {
                current.Children.Remove(GadgetSearch);
            }

            target.Children.Add(GadgetSearch);
        }

        private void UpdateBackButton()
        {
            var showBack = ContentFrame.Content is DeviceDetailPage
                || ContentFrame.Content is AddDevicePage
                || ContentFrame.Content is PairingErrorPage
                || ContentFrame.Content is PairingResetPage;
            BackButton.Visibility = showBack ? Visibility.Visible : Visibility.Collapsed;
        }
    }
}
