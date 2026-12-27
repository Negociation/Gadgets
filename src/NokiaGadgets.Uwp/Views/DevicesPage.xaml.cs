using System;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Controls;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;
using NokiaGadgets.Uwp.ViewModels;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class DevicesPage : Page
    {
        private readonly INavigator _navigator;
        private readonly IDialogService _dialogs;
        private readonly IDeviceOptionSettings _settings;
        private readonly DispatcherTimer _locationRotationTimer;
        private bool _ignoreNextClick;
        private bool _usesList;
        private double _listWidth;

        public DevicesPage()
        {
            ViewModel = App.Services.GetRequiredService<DevicesViewModel>();
            InitializeComponent();
            DataContext = ViewModel;
            _navigator = App.Services.GetRequiredService<INavigator>();
            _dialogs = App.Services.GetRequiredService<IDialogService>();
            _settings = App.Services.GetRequiredService<IDeviceOptionSettings>();
            _locationRotationTimer = new DispatcherTimer
            {
                Interval = TimeSpan.FromMilliseconds(50)
            };
            _locationRotationTimer.Tick += LocationRotationTimer_Tick;
        }

        public DevicesViewModel ViewModel { get; }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            ApplyListingLayout();
            ViewModel.StartLiveUpdates();
            _isListingActive = true;
            ViewModel.Tiles.CollectionChanged -= Tiles_CollectionChanged;
            ViewModel.Tiles.CollectionChanged += Tiles_CollectionChanged;
            App.ReturnedToForeground -= OnReturnedToForeground;
            App.ReturnedToForeground += OnReturnedToForeground;
            var shell = FindShell();
            if (shell != null)
            {
                ApplySearch(shell.GadgetSearchQuery);
            }

            StartLocationRotation();
            await ViewModel.RefreshAsync();
            if (!_isListingActive)
            {
                return;
            }

            shell = FindShell();
            if (shell != null)
            {
                ApplySearch(shell.GadgetSearchQuery);
            }

            ApplyListingLayout();
        }

        protected override void OnNavigatedFrom(NavigationEventArgs e)
        {
            ViewModel.Tiles.CollectionChanged -= Tiles_CollectionChanged;
            StopLocationRotation();
            ViewModel.StopLiveUpdates();
            App.ReturnedToForeground -= OnReturnedToForeground;
            _isListingActive = false;
            base.OnNavigatedFrom(e);
        }

        private static readonly TimeSpan ForegroundRefreshDelay = TimeSpan.FromSeconds(1);
        private static readonly TimeSpan ForegroundFollowUpDelay = TimeSpan.FromSeconds(5);
        private bool _isListingActive;
        private bool _isRefreshingAfterReturn;

        private async void OnReturnedToForeground(object sender, EventArgs e)
        {
            try
            {
                if (!Dispatcher.HasThreadAccess)
                {
                    await Dispatcher.RunAsync(
                        Windows.UI.Core.CoreDispatcherPriority.Normal,
                        () => OnReturnedToForeground(sender, e));
                    return;
                }

                if (!_isListingActive || _isRefreshingAfterReturn)
                {
                    return;
                }

                _isRefreshingAfterReturn = true;
                try
                {
                    // Resuming and leaving the background can both signal the same return.
                    await System.Threading.Tasks.Task.Delay(ForegroundRefreshDelay);
                    if (!_isListingActive)
                    {
                        return;
                    }

                    await ViewModel.RefreshAsync();

                    // Device Hub can publish a reconnection shortly after the app returns.
                    if (_isListingActive && await ViewModel.HasRemovedDevicesAsync())
                    {
                        await System.Threading.Tasks.Task.Delay(ForegroundFollowUpDelay);
                        if (_isListingActive)
                        {
                            await ViewModel.RefreshAsync();
                        }
                    }
                }
                finally
                {
                    _isRefreshingAfterReturn = false;
                }
            }
            catch (Exception exception)
            {
                NokiaGadgets.Uwp.Runtime.Services.RuntimeExceptionLog.Write("DevicesPage.ReturnedToForeground", exception);
            }
        }

        public void ApplySearch(string query)
        {
            ViewModel.ApplySearch(query);
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            ApplyListingLayout();
            StartLocationRotation();
        }

        private void LocationRotationTimer_Tick(object sender, object e)
        {
            ViewModel.ApplyLocationRotation();
        }

        private void StartLocationRotation()
        {
            if (!_locationRotationTimer.IsEnabled)
            {
                _locationRotationTimer.Start();
            }

            ViewModel.ApplyLocationRotation();
        }

        private void StopLocationRotation()
        {
            _locationRotationTimer.Stop();
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyListingLayout();
        }

        private void ApplyListingLayout()
        {
            var windowWidth = ActualWidth > 0
                ? ActualWidth
                : Window.Current == null ? 0 : Window.Current.Bounds.Width;
            var screenPadding = ContentLayout.ResolveScreenHorizontalPadding(windowWidth);
            ApplyListingHeader(windowWidth);
            ContentColumn.Padding = new Thickness(
                screenPadding,
                ListingHeaderLayout.ResolveSectionTopMargin(windowWidth),
                screenPadding,
                0);
            CenteredContent.Apply(this, ContentColumn, ContentLayout.ResolveCenteredContentPadding(windowWidth));
            var listingContentPadding = ContentLayout.ResolveCenteredContentPadding(windowWidth);
            ContentColumn.MaxWidth = ListingLayout.MaxTileContentWidth;
            ContentColumn.Width = ContentLayout.ResolveListingWidth(ActualWidth - listingContentPadding);
            var inset = ContentLayout.ResolveListingInset(ActualWidth);
            var usesList = ListingLayout.UsesList(windowWidth, DevicePlatform.IsDesktop);
            VisualStateManager.GoToState(this, usesList ? "ListListing" : "TileListing", false);
            var listingPadding = usesList
                ? new Thickness(inset, ListingLayout.ListPadding, inset, ListingLayout.ScrollBottomPadding)
                : new Thickness(inset, 0, inset, ListingLayout.ScrollBottomPadding);
            ConnectedDeviceList.Padding = listingPadding;
            ConnectedDeviceRows.Padding = listingPadding;
            ConnectedDeviceList.Visibility = usesList ? Visibility.Collapsed : Visibility.Visible;
            ConnectedDeviceRows.Visibility = usesList ? Visibility.Visible : Visibility.Collapsed;
            var activeListing = usesList ? (ListViewBase)ConnectedDeviceRows : ConnectedDeviceList;
            var inactiveListing = usesList ? (ListViewBase)ConnectedDeviceList : ConnectedDeviceRows;
            if (inactiveListing.ItemsSource != null)
            {
                inactiveListing.ItemsSource = null;
            }

            if (!ReferenceEquals(activeListing.ItemsSource, ViewModel.Tiles))
            {
                activeListing.ItemsSource = ViewModel.Tiles;
            }
            ApplyListingItemContainer(usesList);
            ApplyListingWrap(usesList, inset);
            var listWidth = usesList ? ResolveListItemWidth() : TileLayout.MaxSize;
            _usesList = usesList;
            _listWidth = listWidth;
            ViewModel.ApplyListing(usesList, listWidth);
            ApplyListingScroll(windowWidth, usesList);
        }

        private void ApplyListingScroll(double windowWidth, bool usesList)
        {
            if (ListingPageScroll == null || ListingPageRoot == null)
            {
                return;
            }

            var chainHeader = ListingLayout.ChainsHeaderWithListing(ActualHeight, windowWidth);
            VisualStateManager.GoToState(this, chainHeader ? "ShortListingViewport" : "TallListingViewport", false);
            ListingPageScroll.VerticalScrollMode = chainHeader ? ScrollMode.Enabled : ScrollMode.Disabled;
            ListingPageScroll.VerticalScrollBarVisibility = chainHeader
                ? ScrollBarVisibility.Auto
                : ScrollBarVisibility.Disabled;
            ListingPageRoot.Height = chainHeader ? double.NaN : ActualHeight;

            var listing = usesList ? (ListViewBase)ConnectedDeviceRows : ConnectedDeviceList;
            var other = usesList ? (ListViewBase)ConnectedDeviceList : ConnectedDeviceRows;
            listing.Height = chainHeader ? ResolveChainedListingHeight(usesList) : double.NaN;
            other.Height = double.NaN;
            ScrollViewer.SetVerticalScrollMode(listing, chainHeader ? ScrollMode.Disabled : ScrollMode.Enabled);
            ScrollViewer.SetVerticalScrollBarVisibility(
                listing,
                chainHeader ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto);
        }

        private void Tiles_CollectionChanged(
            object sender,
            System.Collections.Specialized.NotifyCollectionChangedEventArgs e)
        {
            if (!_isListingActive)
            {
                return;
            }

            var windowWidth = ActualWidth > 0
                ? ActualWidth
                : Window.Current == null ? 0 : Window.Current.Bounds.Width;
            if (!ListingLayout.ChainsHeaderWithListing(ActualHeight, windowWidth))
            {
                return;
            }

            // The saved devices arrive before the background scan finishes.
            var listing = _usesList ? (ListViewBase)ConnectedDeviceRows : ConnectedDeviceList;
            var height = ResolveChainedListingHeight(_usesList);
            if (listing.Height != height)
            {
                listing.Height = height;
            }
        }

        private double ResolveChainedListingHeight(bool usesList)
        {
            var count = ViewModel.Tiles == null ? 0 : ViewModel.Tiles.Count;
            if (count <= 0)
            {
                return ListingLayout.MinimumListingViewport;
            }

            if (usesList)
            {
                return (count * ListingLayout.ListItemSlotHeight) + ListingLayout.ScrollBottomPadding;
            }

            var columns = ListingLayout.ResolveItemColumnCount(
                ActualWidth,
                DevicePlatform.IsDesktop,
                ActualWidth);
            var rows = (int)Math.Ceiling(count / (double)Math.Max(1, columns));
            var tileSlot = TileLayout.MaxSize + (ListingLayout.TileMargin * 2);
            return (rows * tileSlot) + ListingLayout.ScrollBottomPadding;
        }

        private void ApplyListingHeader(double windowWidth)
        {
            var height = ListingHeaderLayout.ResolveHeight(windowWidth);
            var headerWidth = ListingHeader.ActualWidth > 0 ? ListingHeader.ActualWidth : ActualWidth;
            ListingHeader.Height = height;
            HeaderTitle.FontSize = ListingHeaderLayout.ResolveTitleSize(windowWidth);
            HeaderDescription.FontSize = ListingHeaderLayout.ResolveDescriptionSize(windowWidth);
            HeaderTitle.MaxWidth = ListingHeaderLayout.ResolveCopyMaxWidth(windowWidth, headerWidth);
            HeaderDescription.MaxWidth = ListingHeaderLayout.ResolveCopyMaxWidth(windowWidth, headerWidth);
            ApplyHeaderScrim(windowWidth, headerWidth);
            var copyPadding = ListingHeaderLayout.ResolveCopyPadding(windowWidth);
            HeaderCopy.Padding = new Thickness(copyPadding, 0, copyPadding, 0);
            var centersCopy = ListingHeaderLayout.CentersCopy(windowWidth);
            HeaderCopy.HorizontalAlignment = centersCopy
                ? HorizontalAlignment.Center
                : HorizontalAlignment.Left;
            var copyAlignment = centersCopy ? TextAlignment.Center : TextAlignment.Left;
            HeaderTitle.TextAlignment = copyAlignment;
            HeaderDescription.TextAlignment = copyAlignment;
            ListingHeader.Clip = new Windows.UI.Xaml.Media.RectangleGeometry
            {
                Rect = new Windows.Foundation.Rect(0, 0, headerWidth, height)
            };
        }

        private void ApplyHeaderScrim(double windowWidth, double headerWidth)
        {
            var scrim = ListingHeaderLayout.ResolveScrim(windowWidth, headerWidth);
            HeaderScrimHold.Offset = scrim.HoldOffset;
            HeaderScrimHold.Color = Windows.UI.Color.FromArgb(scrim.HoldAlpha, 0x14, 0x14, 0x14);
            HeaderScrimEnd.Color = Windows.UI.Color.FromArgb(scrim.EndAlpha, 0x14, 0x14, 0x14);
        }

        private void ApplyListingItemContainer(bool usesList)
        {
            var tileStyle = (Style)Resources["TileItemContainerStyle"];
            if (!ReferenceEquals(ConnectedDeviceList.ItemContainerStyle, tileStyle))
            {
                ConnectedDeviceList.ItemContainerStyle = tileStyle;
            }

            if (usesList)
            {
                var listStyle = (Style)Resources["ListItemContainerStyle"];
                if (!ReferenceEquals(ConnectedDeviceRows.ItemContainerStyle, listStyle))
                {
                    ConnectedDeviceRows.ItemContainerStyle = listStyle;
                }
            }
        }

        private void ApplyListingWrap(bool usesList, double inset)
        {
            var wrap = FindItemsWrapGrid(ConnectedDeviceList);
            if (wrap == null)
            {
                return;
            }

            if (usesList)
            {
                wrap.Orientation = Orientation.Vertical;
                wrap.ItemWidth = ResolveListItemWidth();
                wrap.ItemHeight = ListingLayout.ListItemSlotHeight;
                return;
            }

            wrap.Orientation = Orientation.Horizontal;
            wrap.MaximumRowsOrColumns = ListingLayout.MaxTileColumns;
            wrap.ItemWidth = ListingLayout.TileSlotWidth;
            wrap.ItemHeight = ListingLayout.TileSlotWidth;
        }

        private static ItemsWrapGrid FindItemsWrapGrid(DependencyObject root)
        {
            if (root == null)
            {
                return null;
            }

            var count = Windows.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = Windows.UI.Xaml.Media.VisualTreeHelper.GetChild(root, i);
                var wrap = child as ItemsWrapGrid;
                if (wrap != null)
                {
                    return wrap;
                }

                var nested = FindItemsWrapGrid(child);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private static ScrollViewer FindScrollViewer(DependencyObject root)
        {
            if (root == null)
            {
                return null;
            }

            var count = Windows.UI.Xaml.Media.VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var child = Windows.UI.Xaml.Media.VisualTreeHelper.GetChild(root, i);
                var scroll = child as ScrollViewer;
                if (scroll != null)
                {
                    return scroll;
                }

                var nested = FindScrollViewer(child);
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private async void ConnectedDeviceList_ItemClick(object sender, ItemClickEventArgs e)
        {
            if (_ignoreNextClick)
            {
                _ignoreNextClick = false;
                return;
            }

            await ViewModel.OpenTileAsync(e.ClickedItem as DeviceTileViewModel);
        }

        private void Tile_PointerEntered(object sender, PointerRoutedEventArgs e)
        {
            SetOverflow(sender, Visibility.Visible);
        }

        private void Tile_PointerExited(object sender, PointerRoutedEventArgs e)
        {
            SetOverflow(sender, Visibility.Collapsed);
        }

        private void Tile_Holding(object sender, HoldingRoutedEventArgs e)
        {
            ShowMenu(sender as FrameworkElement);
        }

        private void Tile_RightTapped(object sender, RightTappedRoutedEventArgs e)
        {
            ShowMenu(sender as FrameworkElement);
        }

        private void OverflowButton_Click(object sender, RoutedEventArgs e)
        {
            _ignoreNextClick = true;
            ShowMenu(sender as FrameworkElement);
        }

        private static void SetOverflow(object sender, Visibility visibility)
        {
            var tile = FindTile(sender);
            if (tile == null || tile.IsAddDevice)
            {
                return;
            }

            if (tile.UsesList)
            {
                visibility = Visibility.Visible;
            }

            tile.OverflowVisibility = visibility;
        }

        private void ShowMenu(FrameworkElement element)
        {
            var tile = FindTile(element);
            if (tile == null || tile.IsAddDevice)
            {
                return;
            }

            _ = ShowMenuAsync(element, tile);
        }

        private async System.Threading.Tasks.Task ShowMenuAsync(FrameworkElement element, DeviceTileViewModel tile)
        {
            var isNfc = NokiaNfcUriParser.IsNfcDeviceId(tile.BluetoothAddress);
            var isWired = GenericAudioDiscovery.IsWiredIdentity(tile.BluetoothAddress)
                || tile.Kind == AccessoryKind.GenericAudioWired;
            var pinned = await ViewModel.IsPinnedAsync(tile.BluetoothAddress);
            var menu = new MenuFlyout();
            foreach (var action in DeviceContextMenu.ActionsFor(
                tile.IsConnected,
                showsConnection: !isNfc && !isWired,
                showsWizard: !isNfc,
                isPinned: pinned))
            {
                var item = new MenuFlyoutItem
                {
                    Text = TitleFor(action.Id),
                    Icon = CreateMenuIcon(action.Glyph)
                };
                item.Click += async (s, args) => await RunMenuActionAsync(action.Id, tile);
                menu.Items.Add(item);
            }

            menu.Closed += (s, args) => _ignoreNextClick = false;
            menu.ShowAt(element);
        }

        private async System.Threading.Tasks.Task RunMenuActionAsync(string actionId, DeviceTileViewModel tile)
        {
            switch (actionId)
            {
                case DeviceContextMenu.ConnectId:
                    await ViewModel.ConnectAsync(tile);
                    return;
                case DeviceContextMenu.DisconnectId:
                    await ViewModel.DisconnectAsync(tile);
                    return;
                case DeviceContextMenu.PinId:
                case DeviceContextMenu.UnpinId:
                    await ViewModel.TogglePinAsync(tile);
                    return;
                case DeviceContextMenu.WizardId:
                    ViewModel.OpenWizard(tile);
                    return;
                case DeviceContextMenu.DetailsId:
                    await _dialogs.ShowDeviceDetailsAsync(new DeviceListingDetailsViewModel(tile, _settings));
                    return;
                case DeviceContextMenu.RemoveId:
                    await ConfirmRemoveAsync(tile);
                    return;
            }
        }

        private static string TitleFor(string actionId)
        {
            switch (actionId)
            {
                case DeviceContextMenu.ConnectId:
                    return UiDeviceCopy.ActionTitle(DeviceUseAction.Connect);
                case DeviceContextMenu.DisconnectId:
                    return UiDeviceCopy.ActionTitle(DeviceUseAction.Disconnect);
                case DeviceContextMenu.PinId:
                    return UiCopy.Get(UiStringKeys.ListingPin);
                case DeviceContextMenu.UnpinId:
                    return UiCopy.Get(UiStringKeys.ListingUnpin);
                case DeviceContextMenu.WizardId:
                    return UiCopy.Get(UiStringKeys.ListingWizard);
                case DeviceContextMenu.DetailsId:
                    return UiCopy.Get(UiStringKeys.ListingDetails);
                default:
                    return UiCopy.Get(UiStringKeys.ListingRemoveDevice);
            }
        }

        private static FontIcon CreateMenuIcon(string glyph)
        {
            return new FontIcon
            {
                Glyph = glyph,
                FontFamily = (FontFamily)Application.Current.Resources["IconFont"]
            };
        }

        private async System.Threading.Tasks.Task ConfirmRemoveAsync(DeviceTileViewModel tile)
        {
            var dialog = new GadgetContentDialog
            {
                Title = UiCopy.Get(UiStringKeys.ListingRemoveTitle),
                Content = UiCopy.Format(
                    NokiaGadgets.Domain.ConnectedDevice.IsBluetoothAddress(tile.BluetoothAddress)
                        ? UiStringKeys.ListingRemoveBluetoothBody
                        : UiStringKeys.ListingRemoveBody,
                    tile.DisplayName),
                PrimaryButtonText = UiCopy.Get(UiStringKeys.ListingRemove),
                CloseButtonText = UiCopy.Get(UiStringKeys.ListingCancel)
            };
            GadgetDialogChrome.PrepareForShow(dialog);
            if (await dialog.ShowAsync() != ContentDialogResult.Primary)
            {
                return;
            }

            await ViewModel.RemoveAsync(tile);
        }

        private static DeviceTileViewModel FindTile(object sender)
        {
            var element = sender as FrameworkElement;
            return element == null ? null : element.DataContext as DeviceTileViewModel;
        }

        private double ResolveListItemWidth()
        {
            var listing = ConnectedDeviceRows.Visibility == Visibility.Visible
                ? (FrameworkElement)ConnectedDeviceRows
                : ConnectedDeviceList;
            var scroll = FindScrollViewer(listing);
            var width = scroll != null && scroll.ViewportWidth > 0
                ? scroll.ViewportWidth
                : listing.ActualWidth > 0 ? listing.ActualWidth : ActualWidth;
            var padding = ConnectedDeviceRows.Visibility == Visibility.Visible
                ? ConnectedDeviceRows.Padding
                : ConnectedDeviceList.Padding;
            return Math.Max(0, width - padding.Left - padding.Right);
        }

        private static ShellPage FindShell()
        {
            var root = Window.Current == null ? null : Window.Current.Content as Frame;
            return root == null ? null : root.Content as ShellPage;
        }
    }
}
