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
        private bool _syncingSearch;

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
            if (NavView.SelectedItem == null)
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

            if (ContentFrame.Content is DebugPage)
            {
                NavigationStateStore.Save(NavigationRoutes.Debug, string.Empty);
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
            ApplyMobileContentOffset();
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

        private void ApplyMobileContentOffset()
        {
            if (ContentFrame == null)
            {
                return;
            }

            var top = DevicePlatform.IsDesktop ? 0 : ShellLayout.MobileContentTopMargin;
            ContentFrame.Margin = new Thickness(0, top, 0, 0);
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

            if (NavView.PaneDisplayMode == Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.LeftCompact
                || NavView.PaneDisplayMode == Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.LeftMinimal)
            {
                NavView.IsPaneOpen = false;
            }

            ApplySearchPlacement();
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
            if (PaneQuerySearch != null)
            {
                PaneQuerySearch.PlaceholderText = _viewModel.SearchPlaceholder;
            }

            DevicesNavItem.Content = _viewModel.DevicesTitle;
            SettingsNavItem.Content = _viewModel.SettingsTitle;
            DebugNavItem.Content = _viewModel.DebugTitle;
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
            var windowWidth = GetWindowWidth();
            var isPaneOpen = NavView != null && NavView.IsPaneOpen;
            if (PaneQuerySearch != null && ShellLayout.ShowsPaneSearchBox(windowWidth, isPaneOpen))
            {
                PaneQuerySearch.Focus(FocusState.Programmatic);
                return;
            }

            if (GadgetSearch == null)
            {
                return;
            }

            GadgetSearch.FocusQuery();
        }

        private void MenuButton_Click(object sender, RoutedEventArgs e)
        {
            if (NavView == null)
            {
                return;
            }

            NavView.IsPaneOpen = !NavView.IsPaneOpen;
        }

        private void TitleBarSearchButton_Click(object sender, RoutedEventArgs e)
        {
            OpenSearchFromPane();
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
            else if (ContentFrame.Content != null && !(ContentFrame.Content is DevicesPage))
            {
                ShowDevices();
            }

            UpdateBackButton();
        }

        internal void ShowDevices()
        {
            _suppressNavSelection = true;
            try
            {
                NavView.SelectedItem = FindMenuItem("devices");
            }
            finally
            {
                _suppressNavSelection = false;
            }

            _navigator.NavigateInShellAndClear(NavigationDestination.Devices);
        }

        internal bool TryCloseNavigationPane()
        {
            if (NavView == null || !NavView.IsPaneOpen)
            {
                return false;
            }

            if (NavView.PaneDisplayMode != Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.LeftCompact
                && NavView.PaneDisplayMode != Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.LeftMinimal)
            {
                return false;
            }

            NavView.IsPaneOpen = false;
            return true;
        }

        private void GadgetSearch_QueryChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            ApplySearchQuery(args, GadgetSearch == null ? string.Empty : GadgetSearch.QueryText);
        }

        private void PaneQuerySearch_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            ApplySearchQuery(args, PaneQuerySearch == null ? string.Empty : PaneQuerySearch.Text);
        }

        private void ApplySearchQuery(AutoSuggestBoxTextChangedEventArgs args, string query)
        {
            if (_syncingSearch)
            {
                return;
            }

            if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput
                && args.Reason != AutoSuggestionBoxTextChangeReason.ProgrammaticChange)
            {
                return;
            }

            _viewModel.SearchQuery = query ?? string.Empty;
            SyncSearchBoxes(_viewModel.SearchQuery);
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

        private void SyncSearchBoxes(string query)
        {
            _syncingSearch = true;
            try
            {
                if (GadgetSearch != null && GadgetSearch.QueryText != query)
                {
                    GadgetSearch.SetQuery(query);
                }

                if (PaneQuerySearch != null && PaneQuerySearch.Text != query)
                {
                    PaneQuerySearch.Text = query ?? string.Empty;
                }
            }
            finally
            {
                _syncingSearch = false;
            }
        }

        private void ContentFrame_Navigated(object sender, NavigationEventArgs e)
        {
            UpdateBackButton();
            if (e.Content is DevicesPage devices)
            {
                devices.ApplySearch(_viewModel.SearchQuery);
            }

            if (e.NavigationMode == NavigationMode.Back)
            {
                SyncNavigationSelection(e.Content);
            }
        }

        private void SyncNavigationSelection(object content)
        {
            string tag = null;
            if (content is DevicesPage)
            {
                tag = "devices";
            }
            else if (content is AboutPage)
            {
                tag = "settings";
            }
            else if (content is DebugPage)
            {
                tag = "debug";
            }

            if (tag == null)
            {
                return;
            }

            _suppressNavSelection = true;
            try
            {
                NavView.SelectedItem = FindMenuItem(tag);
            }
            finally
            {
                _suppressNavSelection = false;
            }
        }

        private void ApplyPaneLayout()
        {
            var windowWidth = GetWindowWidth();
            if (windowWidth <= 0 || NavView == null)
            {
                return;
            }

            if (ShellLayout.UsesMinimalPane(windowWidth))
            {
                NavView.PaneDisplayMode = Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.LeftMinimal;
                NavView.IsPaneToggleButtonVisible = false;
                if (_lastWindowWidth <= 0 || _lastWindowWidth >= ShellLayout.PaneCloseBreakpoint)
                {
                    NavView.IsPaneOpen = false;
                }
            }
            else if (ShellLayout.UsesCompactPane(windowWidth))
            {
                NavView.PaneDisplayMode = Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.LeftCompact;
                NavView.IsPaneToggleButtonVisible = true;
                if (_lastWindowWidth <= 0 || _lastWindowWidth >= ShellLayout.CompactPaneBreakpoint
                    || _lastWindowWidth < ShellLayout.PaneCloseBreakpoint)
                {
                    NavView.IsPaneOpen = false;
                }
            }
            else
            {
                NavView.PaneDisplayMode = Microsoft.UI.Xaml.Controls.NavigationViewPaneDisplayMode.Left;
                NavView.IsPaneToggleButtonVisible = true;
                if (_lastWindowWidth < ShellLayout.CompactPaneBreakpoint)
                {
                    NavView.IsPaneOpen = true;
                }
            }

            _lastWindowWidth = windowWidth;
        }

        private void ApplySearchPlacement()
        {
            if (!_isLoaded || GadgetSearch == null || TitleBarSearchSlot == null || ContentFrame == null || PaneQuerySearch == null)
            {
                return;
            }

            var windowWidth = GetWindowWidth();
            var isPaneOpen = NavView != null && NavView.IsPaneOpen;
            var showTitleBarSearchIcon = ShellLayout.ShowsTitleBarSearchIcon(windowWidth, isPaneOpen);
            var showTitleBarSearchBox = ShellLayout.ShowsTitleBarSearchBox(windowWidth, isPaneOpen);
            var showPaneSearch = ShellLayout.ShowsPaneSearch(windowWidth);

            NavView.AutoSuggestBox = showPaneSearch ? PaneQuerySearch : null;
            GadgetSearch.Visibility = showTitleBarSearchBox ? Visibility.Visible : Visibility.Collapsed;
            TitleBarSearchSlot.Visibility = showTitleBarSearchBox ? Visibility.Visible : Visibility.Collapsed;
            SyncSearchBoxes(_viewModel.SearchQuery);

            if (MenuButton != null)
            {
                MenuButton.Visibility = ShellLayout.ShowsTitleBarMenuButton(windowWidth)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            if (AppTitleLogo != null)
            {
                AppTitleLogo.Visibility = ShellLayout.ShowsTitleBarLogo(windowWidth)
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }

            if (TitleBarLeftColumn != null)
            {
                TitleBarLeftColumn.Width = ShellLayout.UsesMinimalPane(windowWidth)
                    ? new GridLength(1, GridUnitType.Star)
                    : GridLength.Auto;
            }

            if (TitleBarMiddleColumn != null)
            {
                TitleBarMiddleColumn.Width = showTitleBarSearchBox
                    ? new GridLength(1, GridUnitType.Star)
                    : new GridLength(0);
            }

            if (TitleBarSearchButton != null)
            {
                TitleBarSearchButton.Visibility = showTitleBarSearchIcon
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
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
