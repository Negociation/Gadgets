using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Runtime.InteropServices.WindowsRuntime;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Uwp.Controls;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;
using NokiaGadgets.Uwp.ViewModels;
using Windows.Devices.Bluetooth;
using Windows.Media.Devices;
using Windows.Storage;
using Windows.Storage.Pickers;
using Windows.Storage.Streams;
using Windows.System;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using Windows.UI;
using Windows.UI.Core;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Media.Imaging;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp.Views
{
    public sealed partial class DeviceDetailPage : Page
    {
        private DeviceDetailViewModel _detail;

        private DeviceCustomizeView _familyCustomizeView;

        private readonly DeviceDetailViewModelFactory _detailFactory;

        private readonly INavigator _navigator;

        private DevicePageViewModel _viewModel;

        private string _address = string.Empty;

        public string BluetoothAddress => _address;

        private BluetoothLEDevice _mismatchDevice;

        private PairingKeyMismatchMonitor _mismatchMonitor;

        private bool _mismatchShown;

        private bool _watchingAudioDefaults;

        private bool _suppressCustomizeEvents;

        private bool _customizeButtonHintDismissed;

        private Grid _customizeIconGrid;
        private Image _penPressureCurveImage;
        private Canvas _jblEqualizerCanvas;
        private Slider[] _jblEqualizerSliders = Array.Empty<Slider>();
        private float[] _jblEqualizerGains = Array.Empty<float>();
        private JblEqFamily _jblEqualizerFamily;
        private bool _jblEqualizerDragging;

        private bool _suppressPinEvents;

        private bool _suppressNotificationEvents = true;

        private int _notificationBindRetries;

        private bool _showingSection;

        private bool _expandingOptionList;

        private int _optionListMeasureRetries;

        private int _loadGeneration;

        private void ApplyDetailCopy()
        {
            FindEmptyText.Text = UiCopy.Get(UiStringKeys.DeviceFindEmpty);
            FindLocationCaption.Text = UiCopy.Get(UiStringKeys.ListingLastLocation);
            ExclusionHelpText.Text = _detail != null && _detail.UsesInclusionList
                ? UiCopy.Get(TreasureTagInclusionChrome.HelpKey(_detail.IsTagAlertEnabled))
                : UiCopy.Get(UiStringKeys.DeviceExclusionHelp);
            ExclusionSearch.PlaceholderText = UiCopy.Get(UiStringKeys.DeviceExclusionSearchPlaceholder);
            CompactInUse.Text = UiCopy.Get(UiStringKeys.DeviceInUse);
            HeroInUse.Text = UiCopy.Get(UiStringKeys.DeviceInUse);
        }

        private int _findMapWidth;

        private int _findMapHeight;

        private int _findMapGeneration;

        public DeviceDetailPage()
        {
            InitializeComponent();
            ApplyDetailCopy();
            HeroBlock.SizeChanged += (sender, args) =>
            {
                ApplyOverviewBottomPadding();
                ApplyOverviewScroll();
            };
            OptionList.Loaded += (sender, args) => ExpandOptionList();
            OptionList.SizeChanged += OptionList_SizeChanged;
            _detailFactory = App.Services.GetRequiredService<DeviceDetailViewModelFactory>();
            _navigator = App.Services.GetRequiredService<INavigator>();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            ApplyDetailLayout();
            _viewModel = e.Parameter as DevicePageViewModel;
            if (_viewModel == null)
            {
                var address = e.Parameter as string;
                if (string.IsNullOrWhiteSpace(address))
                {
                    HeroName.Text = UiCopy.Get(UiStringKeys.DeviceUnknown);
                    return;
                }

                _viewModel = DevicePageViewModelFactory.CreateFromAddress(address);
            }

            if (_detail != null)
            {
                _detail.StopLiveUpdates();
                _detail.LiveConnectionChanged -= Detail_LiveConnectionChanged;
                _detail.PlaySoundChanged -= Detail_PlaySoundChanged;
            }

            _detail = _detailFactory.Create(_viewModel.Profile.Kind);
            DeviceViewCatalog.For(_viewModel.Profile.Kind);
            _familyCustomizeView = DeviceCustomizeViewFactory.Create(_viewModel.Profile.Kind);
            FamilyCustomizeHost.Content = _familyCustomizeView;
            _detail.PlaySoundChanged += Detail_PlaySoundChanged;
            _detail.LiveConnectionChanged += Detail_LiveConnectionChanged;
            _detail.StartLiveUpdates();
            _address = _viewModel.BluetoothAddress;
            _detail.Attach(_viewModel);
            DataContext = _detail;
            _suppressNotificationEvents = true;
            ApplyStoredNotificationChoices();
            var displayName = ReadSetting("accessory-name", _viewModel.DisplayName);
            BindPartial(displayName);
            StartAudioDefaultWatch();
            ShowOverview();
            InlineActionStatus.Text = string.Empty;
            await CompleteLoadAsync(displayName);
            await StartKeyMismatchWatchAsync();
        }

        private void BindPartial(string displayName)
        {
            HeroName.Text = displayName;
            CompactName.Text = displayName;
            HeroIcon.Source = _viewModel.IconSource;
            CompactIcon.Source = _viewModel.ListIconSource;
            HeroOverlayIcon.Source = _viewModel.OverlayIconSource;
            CompactOverlayIcon.Source = _viewModel.OverlayIconSource;
            HeroOverlayIcon.Visibility = _viewModel.OverlayVisibility;
            CompactOverlayIcon.Visibility = DeviceCompactBarChrome.ShowsReminderOverlay(_viewModel.Profile.IconKey)
                ? Visibility.Visible
                : Visibility.Collapsed;
            ApplyHeroIconSize();
            ApplyCompactOverlaySize();
            ApplyHeroStatus();
            _suppressPinEvents = true;
            OptionList.ItemsSource = _viewModel.OverviewItems;
            _suppressPinEvents = false;
            ExpandOptionList();
            ApplyLoadVisuals();
        }

        private async System.Threading.Tasks.Task CompleteLoadAsync(string displayName)
        {
            var generation = ++_loadGeneration;
            ApplyLoadVisuals();
            await _detail.LoadAsync();
            if (generation != _loadGeneration || _viewModel == null)
            {
                return;
            }

            displayName = ReadSetting("accessory-name", _viewModel.DisplayName);
            ApplyStoredNotificationChoices();
            BindPartial(displayName);
            _suppressPinEvents = true;
            await BindInlineActionsAsync(_viewModel.IsConnected);
            _suppressPinEvents = false;
            FindStatusText.Text = _detail.FindStatus;
            await BindFindLocationPreviewAsync();
            BindFindPlaySound();
            BindActions(FindActionsPanel, FindActionsForDisplay(), FindStatusMessage);
            FindEmptyText.Visibility = _viewModel.Experience.FindActions.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            BindCustomizeCards();
            BindCustomizeButtonHint();
            if (generation != _loadGeneration)
            {
                return;
            }

            ApplyLoadVisuals();
        }

        private void Page_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplyDetailLayout();
        }

        private void ApplyDetailLayout()
        {
            var windowWidth = Window.Current == null ? ActualWidth : Window.Current.Bounds.Width;
            var screenPadding = ContentLayout.ResolveScreenHorizontalPadding(windowWidth);
            DetailRoot.Padding = new Thickness(0, DeviceHeroLayout.CompactBarTopOffset, 0, 24);
            OptionList.Margin = new Thickness(0, DeviceHeroLayout.OptionsTopMargin, 0, 0);
            OverviewContent.Padding = new Thickness(screenPadding, DeviceHeroLayout.PageTopPadding, screenPadding, 0);
            ApplyOverviewBottomPadding();
            SectionContent.Padding = new Thickness(screenPadding, 0, screenPadding, 0);
            SectionTitle.Margin = new Thickness(screenPadding, 0, screenPadding, 16);
            var contentPadding = ContentLayout.ResolveCenteredContentPadding(windowWidth);
            CenteredContent.Apply(this, ContentColumn, contentPadding);
            CenteredContent.Apply(this, SectionColumn, contentPadding);
            ApplyHeroIconSize();
            ApplyFindMapHeight();
            ApplyCompactBarChrome();
            ApplySectionScrollPadding();
            ApplyOverviewScroll();
            ApplyCompactOptionButtons();
            ExpandOptionList();
            QueueOptionListExpand();
        }

        private void ApplyCompactOptionButtons()
        {
            var windowWidth = Window.Current == null ? ActualWidth : Window.Current.Bounds.Width;
            var stackControl = SettingsLayout.StacksControlBelowCopy(windowWidth);
            CompactOptionChrome.StackControlBelowCopy(FindPlaySoundDescription, FindPlaySoundButton, stackControl);
            if (!stackControl)
            {
                FindPlaySoundButton.Margin = new Thickness(12, 0, 0, 0);
            }

            QuietZoneAddButton.HorizontalAlignment = stackControl
                ? HorizontalAlignment.Stretch
                : HorizontalAlignment.Left;
        }

        private void ApplyHeroIconSize()
        {
            var windowWidth = Window.Current == null ? ActualWidth : Window.Current.Bounds.Width;
            var iconKey = _viewModel == null ? null : _viewModel.Profile.IconKey;
            var size = DeviceHeroLayout.ResolveHeroSize(iconKey, windowWidth);
            HeroIcon.Width = size.Width;
            HeroIcon.Height = size.Height;
            HeroIconHost.Width = size.Width;
            HeroIconHost.Height = size.Height;
            var overlay = TreasureTagOverlayLayout.ForHero(size.Height, iconKey);
            HeroOverlayIcon.Width = overlay.Size;
            HeroOverlayIcon.Height = overlay.Size;
            HeroOverlayIcon.HorizontalAlignment = HorizontalAlignment.Center;
            HeroOverlayIcon.VerticalAlignment = VerticalAlignment.Center;
            HeroOverlayIcon.Margin = new Thickness(overlay.LeftMargin, 0, -overlay.LeftMargin, 0);
        }

        private void ApplyCompactOverlaySize()
        {
            var overlay = TreasureTagOverlayLayout.ForListIcon(48);
            CompactOverlayIcon.Width = overlay.Size;
            CompactOverlayIcon.Height = overlay.Size;
            CompactOverlayIcon.Margin = new Thickness(0, overlay.TopMargin, 0, 0);
        }

        public bool IsShowingSection => _showingSection;

        public bool TryHandleBack()
        {
            if (!_showingSection)
            {
                return false;
            }

            if (_addingQuietZones)
            {
                _ = ShowQuietZoneSectionAsync();
                return true;
            }

            if (QuietZoneSection.Visibility == Visibility.Visible)
            {
                var customize = _viewModel == null
                    ? null
                    : _viewModel.Options.FirstOrDefault(option => option.Id == "personalizar");
                if (customize != null)
                {
                    ShowSection(customize);
                    return true;
                }
            }

            ShowOverview();
            return true;
        }

        private async void OptionList_ItemClick(object sender, ItemClickEventArgs e)
        {
            var settingsLaunch = e.ClickedItem as SettingsLaunchSectionViewModel;
            if (settingsLaunch != null)
            {
                await WindowsPenSettingsLauncher.OpenAsync(settingsLaunch.LaunchUri).ConfigureAwait(true);
                return;
            }

            var notification = e.ClickedItem as DeviceNotificationOptionViewModel;
            if (notification != null && notification.ControlKind == DeviceNotificationControlKind.Navigate)
            {
                await ShowExclusionSectionAsync(notification.Title).ConfigureAwait(true);
                return;
            }

            var option = e.ClickedItem as DeviceOptionViewModel;
            if (option == null)
            {
                return;
            }

            if (option.ActionKind != DeviceOptionActionKind.OpenSection)
            {
                return;
            }

            ShowSection(option);
        }

        private void ShowOverview()
        {
            _showingSection = false;
            OverviewPane.Visibility = Visibility.Visible;
            SectionPane.Visibility = Visibility.Collapsed;
            QuietZoneSection.Visibility = Visibility.Collapsed;
            AddQuietZoneSection.Visibility = Visibility.Collapsed;
            ExclusionSection.Visibility = Visibility.Collapsed;
            _addingQuietZones = false;
            ApplyCompactBarChrome();
            ApplyOverviewScroll();
        }

        private async void ShowSection(DeviceOptionViewModel option)
        {
            _showingSection = true;
            OverviewPane.Visibility = Visibility.Collapsed;
            SectionPane.Visibility = Visibility.Visible;
            SectionTitle.Text = option.Title;
            FindSection.Visibility = option.Id == "encontrar" ? Visibility.Visible : Visibility.Collapsed;
            CustomizeSection.Visibility = option.Id == "personalizar" ? Visibility.Visible : Visibility.Collapsed;
            if (option.Id == "personalizar")
            {
                await _detail.LoadCustomizeAsync(ReadSetting("accessory-name", _viewModel.DisplayName));
                BindCustomizeCards();
                BindCustomizeButtonHint();
            }

            ExclusionSection.Visibility = Visibility.Collapsed;
            QuietZoneSection.Visibility = Visibility.Collapsed;
            AddQuietZoneSection.Visibility = Visibility.Collapsed;
            _addingQuietZones = false;
            ApplyCompactBarChrome();
            ApplyScrollState(DeviceHeroScroll.ForSection());
            CompactBar.UpdateLayout();
            ApplySectionScrollPadding();
            SectionScroll.ChangeView(null, 0, null, true);
        }

        private void OverviewPane_ViewChanged(object sender, ScrollViewerViewChangedEventArgs e)
        {
            ApplyOverviewScroll();
        }

        private void CompactBar_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplySectionScrollPadding();
            ApplyOverviewScroll();
        }

        private void CompactBarShadow_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            ApplySectionScrollPadding();
            ApplyOverviewScroll();
        }

        private void ApplyOverviewScroll()
        {
            if (_showingSection)
            {
                return;
            }

            var fadeDistance = HeroBlock.ActualHeight;
            ApplyScrollState(DeviceHeroScroll.ForOverview(
                OverviewPane.VerticalOffset,
                fadeDistance,
                OverviewPane.ScrollableHeight));
        }

        private void ApplyScrollState(DeviceHeroScrollState state)
        {
            HeroBlock.Opacity = state.HeroOpacity;
            CompactBarShadow.Opacity = state.BarOpacity;
            CompactBarShadow.Visibility = state.BarVisible ? Visibility.Visible : Visibility.Collapsed;
            ApplyCompactBarChrome();
            CompactBarShadow.UpdateLayout();
            ApplyOverviewContentPadding(state);
            OverviewPane.Margin = new Thickness(0);
        }

        private double CompactBarHeight()
        {
            return Math.Max(CompactBar.ActualHeight, CompactBarShadow.ActualHeight);
        }

        private void ApplyOverviewContentPadding(DeviceHeroScrollState state)
        {
            var padding = OverviewContent.Padding;
            var top = _showingSection
                ? 0
                : DeviceHeroScroll.OverviewContentPaddingTop(
                    state.BarVisible,
                    CompactBarHeight(),
                    DeviceHeroLayout.PageTopPadding);
            OverviewContent.Padding = new Thickness(padding.Left, top, padding.Right, padding.Bottom);
        }

        private void ApplyCompactBarChrome()
        {
            var chrome = _showingSection
                ? DeviceCompactBarChrome.ForSection()
                : DeviceCompactBarChrome.ForOverview();
            CompactBar.Background = (Brush)Application.Current.Resources["AppAcrylicBrush"];
            CompactBarShadow.ShadowOpacity = chrome.ShowsBottomShadow && CompactBarShadow.Visibility == Visibility.Visible
                ? 0.45
                : 0;
            var windowWidth = Window.Current == null ? ActualWidth : Window.Current.Bounds.Width;
            var left = 24 + ContentLayout.ResolveScreenHorizontalPadding(windowWidth);
            CompactBar.Padding = new Thickness(left, 10, left, 10);
        }

        private void ApplyOverviewBottomPadding()
        {
            var padding = OverviewContent.Padding;
            OverviewContent.Padding = new Thickness(
                padding.Left,
                padding.Top,
                padding.Right,
                DeviceHeroScroll.OverviewBottomPadding(HeroBlock.ActualHeight));
        }

        private void RelatedSupportSection_ExpandedChanged(object sender, RoutedEventArgs e)
        {
            ExpandOptionList();
            QueueOptionListExpand();
        }

        private void OptionList_SizeChanged(object sender, SizeChangedEventArgs e)
        {
            if (Math.Abs(e.PreviousSize.Width - e.NewSize.Width) > 0.5)
            {
                ExpandOptionList();
                QueueOptionListExpand();
            }
        }

        private async void QueueOptionListExpand()
        {
            await Dispatcher.RunAsync(Windows.UI.Core.CoreDispatcherPriority.Low, ExpandOptionList);
        }

        private void ExpandOptionList()
        {
            if (_expandingOptionList)
            {
                return;
            }

            _expandingOptionList = true;
            var previousHeight = OptionList.Height;
            try
            {
                OptionList.Height = DeviceOptionListLayout.UnconstrainedMeasureHeight;
                OptionList.UpdateLayout();
                var innerScroll = FindScrollViewer(OptionList);
                if (innerScroll == null)
                {
                    OptionList.Height = previousHeight;
                    return;
                }

                innerScroll.VerticalScrollMode = ScrollMode.Disabled;
                innerScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Disabled;
                innerScroll.HorizontalScrollMode = ScrollMode.Disabled;
                var contentHeight = MeasureOptionListContentHeight(innerScroll);
                var availableHeight = OverviewPane.ViewportHeight;
                var resolvedHeight = DeviceOptionListLayout.ResolveHeight(previousHeight, contentHeight, availableHeight);
                if (contentHeight <= 0)
                {
                    OptionList.Height = previousHeight;
                    if (OptionList.Items.Count > 0 && _optionListMeasureRetries < 3)
                    {
                        _optionListMeasureRetries++;
                        QueueOptionListExpand();
                    }
                }
                else if (DeviceOptionListLayout.ShouldAssignHeight(previousHeight, resolvedHeight))
                {
                    OptionList.Height = resolvedHeight;
                }
                else
                {
                    OptionList.Height = previousHeight;
                }

                if (contentHeight > 0)
                {
                    _optionListMeasureRetries = 0;
                }
            }
            finally
            {
                _expandingOptionList = false;
            }
        }

        private double MeasureOptionListContentHeight(ScrollViewer innerScroll)
        {
            var containersHeight = 0d;
            var realized = 0;
            for (var index = 0; index < OptionList.Items.Count; index++)
            {
                var container = OptionList.ContainerFromIndex(index) as FrameworkElement;
                if (container == null || container.ActualHeight <= 0)
                {
                    continue;
                }

                realized++;
                containersHeight += container.ActualHeight + container.Margin.Top + container.Margin.Bottom;
            }

            if (realized == OptionList.Items.Count && containersHeight > 0)
            {
                containersHeight += OptionList.Padding.Top + OptionList.Padding.Bottom;
            }

            var measuredContentHeight = realized == OptionList.Items.Count ? containersHeight : 0;
            return DeviceOptionListLayout.ResolveContentHeight(measuredContentHeight, innerScroll.ExtentHeight);
        }

        private static ScrollViewer FindScrollViewer(DependencyObject root)
        {
            if (root is ScrollViewer viewer)
            {
                return viewer;
            }

            var count = VisualTreeHelper.GetChildrenCount(root);
            for (var i = 0; i < count; i++)
            {
                var nested = FindScrollViewer(VisualTreeHelper.GetChild(root, i));
                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }

        private void ApplySectionScrollPadding()
        {
            var top = DeviceHeroScroll.SectionScrollPaddingTop(CompactBarHeight());
            var padding = SectionContent.Padding;
            SectionContent.Padding = new Thickness(padding.Left, top, padding.Right, padding.Bottom);
        }

        private async System.Threading.Tasks.Task BindInlineActionsAsync(bool connected)
        {
            var useOption = FindOption("usar");
            if (useOption != null)
            {
                if (NokiaNfcUriParser.IsNfcDeviceId(_address)
                    || GenericAudioDiscovery.IsWiredIdentity(_address))
                {
                    useOption.IsConnected = connected;
                    if (GenericAudioDiscovery.IsWiredIdentity(_address))
                    {
                        useOption.Description = connected
                            ? UiCopy.Get(UiStringKeys.DeviceUseWiredConnectedDescription)
                            : UiCopy.Get(UiStringKeys.DeviceUseWiredDisconnectedDescription);
                    }
                }
                else
                {
                    var use = DeviceUseSection.For(connected);
                    useOption.Description = connected
                        ? UiCopy.Get(UiStringKeys.DeviceUseConnectedDescription)
                        : UiCopy.Get(UiStringKeys.DeviceUseDisconnectedDescription);
                    useOption.RefreshConnectTitle(connected, _detail.IsConnectionBusy);
                    useOption.IsConnected = connected;
                }
            }

            var pinOption = FindOption("fixar");
            if (pinOption != null)
            {
                pinOption.IsPinned = await _detail.IsPinnedAsync();
            }

            var playOption = FindOption("play-sound");
            if (playOption != null)
            {
                playOption.IsConnected = connected;
                playOption.RefreshPlaySoundTitle(_detail.IsOverviewPlaySoundActive);
            }

            OptionList.ItemsSource = null;
            OptionList.ItemsSource = _viewModel.OverviewItems;
            ExpandOptionList();
            BindNotificationOptions();
            QueueOptionListExpand();
        }

        private async void Detail_LiveConnectionChanged(object sender, EventArgs e)
        {
            if (_viewModel == null || _detail == null)
            {
                return;
            }

            ApplyHeroStatus();
            await BindInlineActionsAsync(_viewModel.IsConnected);
            RefreshConnectButton();
        }

        private DeviceOptionViewModel FindOption(string id)
        {
            return _viewModel == null ? null : _viewModel.Options.FirstOrDefault(option => option.Id == id);
        }

        protected override async void OnNavigatedFrom(NavigationEventArgs e)
        {
            PersistVisibleNotificationChoices();
            PersistVisibleNotificationToggles();
            _loadGeneration++;
            StopAudioDefaultWatch();
            StopKeyMismatchWatch();
            if (_detail != null)
            {
                if (_detail is JblControlDetailViewModel jblDetail)
                {
                    jblDetail.StopPartyBoxHeartbeat();
                }

                await _detail.StopPlaySoundIfNeededAsync();
                _detail.StopLiveUpdates();
                _detail.LiveConnectionChanged -= Detail_LiveConnectionChanged;
                _detail.PlaySoundChanged -= Detail_PlaySoundChanged;
            }

            base.OnNavigatedFrom(e);
        }

        private string ReadSetting(string optionId, string fallback)
        {
            return _detail == null ? fallback : _detail.ReadSetting(optionId, fallback);
        }
    }
}
