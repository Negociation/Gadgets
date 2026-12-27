using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using NokiaGadgets.Core;
using NokiaGadgets.Domain;
using NokiaGadgets.Persistence;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;
using NokiaGadgets.Uwp.ViewModels;
using NokiaGadgets.Uwp.Views;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.ApplicationModel.AppService;
using Windows.ApplicationModel.Background;
using Windows.ApplicationModel.Core;
using Windows.UI.Notifications;
using Windows.Foundation;
using Windows.Foundation.Metadata;
using Windows.UI;
using Windows.UI.ViewManagement;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;

namespace NokiaGadgets.Uwp
{
    sealed partial class App : Application
    {
        public App()
        {
            UnhandledException += OnUnhandledException;
            TaskScheduler.UnobservedTaskException += OnUnobservedTaskException;
            WinRtAppLanguageSettings.ApplySavedOverride();
            InitializeComponent();
            Suspending += OnSuspending;
            Resuming += OnResuming;
            EnteredBackground += OnEnteredBackground;
            LeavingBackground += OnLeavingBackground;
        }

        private static readonly string[] DisabledBackgroundKeys =
        {
            "ButtonBackgroundDisabled",
            "AccentButtonBackgroundDisabled",
            "ToggleButtonBackgroundDisabled",
            "ComboBoxBackgroundDisabled",
            "TextControlBackgroundDisabled",
            "TextBoxBackgroundDisabled"
        };

        private static void ApplyMobileSurfaces()
        {
            var resources = Current.Resources;
            SetSurface(resources, "SettingsSurfaceBrush", SurfacePalette.MobileDetailGray);
            SetSurface(resources, "DisconnectedTileBrush", SurfacePalette.MobileDisabledGray);
            SetSurface(resources, "AddDeviceTileBrush", SurfacePalette.MobileAddDeviceGray);
            foreach (var key in DisabledBackgroundKeys)
            {
                SetSurface(resources, key, SurfacePalette.MobileDisabledGray);
            }

            foreach (var theme in new[] { "Default", "Dark" })
            {
                ResourceDictionary dictionary;
                if (resources.ThemeDictionaries.ContainsKey(theme)
                    && resources.ThemeDictionaries[theme] is ResourceDictionary existing)
                {
                    dictionary = existing;
                }
                else
                {
                    dictionary = new ResourceDictionary();
                    resources.ThemeDictionaries[theme] = dictionary;
                }

                foreach (var key in DisabledBackgroundKeys)
                {
                    SetSurface(dictionary, key, SurfacePalette.MobileDisabledGray);
                }
            }
        }

        private static void SetSurface(ResourceDictionary resources, string key, byte gray)
        {
            var color = Color.FromArgb(255, gray, gray, gray);
            if (resources.ContainsKey(key) && resources[key] is SolidColorBrush brush)
            {
                brush.Color = color;
                return;
            }

            resources[key] = new SolidColorBrush(color);
        }

        private static void ApplyHostBackdropSurface()
        {
            if (!DevicePlatform.IsDesktop)
            {
                ApplyMobileSurfaces();
            }

            if (!ApiInformation.IsTypePresent("Windows.UI.Xaml.Media.AcrylicBrush"))
            {
                return;
            }

            try
            {
                Current.Resources["AppAcrylicBrush"] = CreateHostBackdropAcrylicBrush();
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("App.ApplyHostBackdropSurface", exception);
            }
        }

        private static AcrylicBrush CreateHostBackdropAcrylicBrush()
        {
            var tint = Color.FromArgb(255, 51, 51, 51);
            if (Current.Resources.TryGetValue("SystemAltHighColor", out var themeTint) && themeTint is Color themeColor)
            {
                tint = themeColor;
            }

            return new AcrylicBrush
            {
                BackgroundSource = AcrylicBackgroundSource.HostBackdrop,
                TintColor = tint,
                TintOpacity = 0.8,
                FallbackColor = tint
            };
        }

        private static void OnUnhandledException(object sender, Windows.UI.Xaml.UnhandledExceptionEventArgs e)
        {
            RuntimeExceptionLog.Write("App.UnhandledException", e.Exception);
            try
            {
                var path = Path.Combine(Windows.Storage.ApplicationData.Current.LocalFolder.Path, "crash.txt");
                File.WriteAllText(
                    path,
                    e.Exception == null
                        ? e.Message
                        : e.Exception + Environment.NewLine + e.Message);
            }
            catch (Exception logException)
            {
                RuntimeExceptionLog.Write("App.UnhandledException.crash", logException);
            }

            e.Handled = true;
        }

        private static void OnUnobservedTaskException(object sender, UnobservedTaskExceptionEventArgs e)
        {
            RuntimeExceptionLog.Write("App.UnobservedTaskException", e.Exception);
            e.SetObserved();
        }

        public static IServiceProvider Services { get; private set; }

        public static string PendingLaunchArguments { get; set; }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            if (!(Window.Current.Content is Frame rootFrame))
            {
                rootFrame = new Frame();
                rootFrame.Background = new SolidColorBrush(Colors.Transparent);
                rootFrame.NavigationFailed += OnNavigationFailed;
                Window.Current.Content = rootFrame;
            }

            if (Services == null)
            {
                ConfigureServices();
            }

            if (e.PrelaunchActivated == false)
            {
                WinRtUiOpenSettings.SetOpen(true);
                ApplyLaunchState((int)e.PreviousExecutionState, e.Arguments);
                EnsureRoot(rootFrame, PendingLaunchArguments);
                SyncTreasureTagListenOwner();
                _ = StartMonitorAndSyncListenOwnerAsync();
            }
        }

        private static async Task StartMonitorAndSyncListenOwnerAsync()
        {
            ForegroundAccessoryEvents.Start();
            await AccessoryMonitorHost.EnsureStartedAsync(requestStartup: true).ConfigureAwait(true);
            await Task.Delay(TimeSpan.FromSeconds(3)).ConfigureAwait(true);
            SyncTreasureTagListenOwner();
        }

        protected override void OnBackgroundActivated(BackgroundActivatedEventArgs args)
        {
            if (Services == null)
            {
                ConfigureServices();
            }

            SyncTreasureTagListenOwner();
            if (args.TaskInstance.TriggerDetails is AppServiceTriggerDetails)
            {
                MonitorAppServiceHost.Handle(args.TaskInstance);
            }
        }

        protected override async void OnActivated(IActivatedEventArgs args)
        {
            try
            {
                await ActivateAsync(args);
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("App.OnActivated", exception);
            }
        }

        private async Task ActivateAsync(IActivatedEventArgs args)
        {
            if (!(Window.Current.Content is Frame rootFrame))
            {
                rootFrame = new Frame();
                rootFrame.Background = new SolidColorBrush(Colors.Transparent);
                rootFrame.NavigationFailed += OnNavigationFailed;
                Window.Current.Content = rootFrame;
            }

            if (Services == null)
            {
                ConfigureServices();
            }

            if (args.Kind == ActivationKind.StartupTask)
            {
                await AccessoryMonitorHost.EnsureStartedAsync(requestStartup: true);
                Window.Current.Activate();
                Application.Current.Exit();
                return;
            }

            var nfc = Services.GetRequiredService<INfcAccessoryService>();
            string wizardId = null;
            if (args.Kind == ActivationKind.Protocol)
            {
                var protocol = (ProtocolActivatedEventArgs)args;
                wizardId = WizardLaunchUri.ParseDeviceId(protocol.Uri.OriginalString)
                    ?? WizardLaunchUri.ParseDeviceId(protocol.Uri.ToString());
                if (!string.IsNullOrWhiteSpace(wizardId))
                {
                    PendingLaunchArguments = WizardLaunchUri.PendingLaunch(wizardId);
                    EnsureRoot(rootFrame, PendingLaunchArguments);
                    _ = nfc.InitializeAsync();
                    ForegroundAccessoryEvents.Start();
                    _ = AccessoryMonitorHost.EnsureStartedAsync(requestStartup: true);
                    return;
                }
            }

            await nfc.InitializeAsync();

            if (args.Kind == ActivationKind.Protocol)
            {
                var protocol = (ProtocolActivatedEventArgs)args;
                var deviceId = await nfc.IngestUriAsync(protocol.Uri.OriginalString)
                    ?? await nfc.IngestUriAsync(protocol.Uri.ToString());
                if (!string.IsNullOrWhiteSpace(deviceId))
                {
                    PendingLaunchArguments = "device=" + deviceId;
                }
            }

            if (args is ToastNotificationActivatedEventArgs toast)
            {
                PendingLaunchArguments = toast.Argument;
            }

            ApplyLaunchState((int)args.PreviousExecutionState, PendingLaunchArguments);
            EnsureRoot(rootFrame, PendingLaunchArguments);
            SyncTreasureTagListenOwner();
            _ = StartMonitorAndSyncListenOwnerAsync();
        }

        private static void ApplyLaunchState(int previousExecutionState, string arguments)
        {
            if (!string.IsNullOrWhiteSpace(arguments))
            {
                PendingLaunchArguments = arguments;
            }

            if (NavigationRestorePolicy.ShouldRestore(previousExecutionState)
                && string.IsNullOrWhiteSpace(DeviceLaunchParser.TryGetAddress(PendingLaunchArguments)))
            {
                string route;
                string address;
                if (NavigationStateStore.TryLoad(out route, out address))
                {
                    PendingLaunchArguments = NavigationStateStore.LaunchArguments(route, address);
                }
            }
            else if (NavigationRestorePolicy.ShouldClear(previousExecutionState))
            {
                NavigationStateStore.Clear();
            }
        }

        internal static void SyncTreasureTagListenOwner()
        {
            if (Services == null)
            {
                return;
            }

            var watcher = Services.GetRequiredService<WinRtTreasureTagAlertWatcher>();
            if (TreasureTagGattListenOwner.ShouldUwpListen(WinRtMonitorHeartbeat.IsAlive()))
            {
                watcher.Start();
                return;
            }

            watcher.Stop();
        }

        internal static void EnsureRoot(Frame rootFrame, string arguments)
        {
            ApplyHostBackdropSurface();
            var navigator = Services.GetRequiredService<INavigator>();
            navigator.AttachRootFrame(rootFrame);
            RegisterHardwareBack();

            if (ShellLaunchNavigation.OpensPreWizard(arguments)
                || ShellLaunchNavigation.OpensPreWizard(PendingLaunchArguments))
            {
                var wizardId = WizardLaunchUri.DeviceIdFromPending(arguments)
                    ?? WizardLaunchUri.DeviceIdFromPending(PendingLaunchArguments);
                PendingLaunchArguments = string.Empty;
                navigator.NavigateAndClear(NavigationDestination.PreWizard, wizardId);
            }
            else if (rootFrame.Content is ShellPage shell)
            {
                shell.OpenPendingLaunch();
            }
            else if (rootFrame.Content is PreWizardPage || rootFrame.Content is DeviceWizardPage)
            {
                if (!string.IsNullOrWhiteSpace(arguments) && arguments.StartsWith("device=", StringComparison.OrdinalIgnoreCase))
                {
                    navigator.NavigateAndClear(NavigationDestination.AppShell, arguments);
                }
            }
            else
            {
                navigator.NavigateAndClear(NavigationDestination.AppShell, arguments);
            }

            if (DevicePlatform.IsDesktop)
            {
                ApplicationView.GetForCurrentView().SetPreferredMinSize(new Size(ShellLayout.MinWindowWidth, ShellLayout.MinWindowHeight));
            }
            else
            {
                RootShellChrome.HideMobileStatusBar();
            }

            if (!(rootFrame.Content is PreWizardPage) && !(rootFrame.Content is DeviceWizardPage))
            {
                ExtendAcrylicTitleBar();
            }

            Window.Current.Activate();
        }

        private static Windows.UI.Core.SystemNavigationManager _systemNavigation;

        private static void RegisterHardwareBack()
        {
            var navigation = Windows.UI.Core.SystemNavigationManager.GetForCurrentView();
            if (ReferenceEquals(_systemNavigation, navigation))
            {
                return;
            }

            if (_systemNavigation != null)
            {
                _systemNavigation.BackRequested -= OnSystemBackRequested;
            }

            _systemNavigation = navigation;
            _systemNavigation.BackRequested += OnSystemBackRequested;
        }

        private static void OnSystemBackRequested(object sender, Windows.UI.Core.BackRequestedEventArgs e)
        {
            if (e.Handled || Services == null)
            {
                return;
            }

            try
            {
                if (Services.GetRequiredService<INavigator>() is IBackNavigator navigator)
                {
                    e.Handled = navigator.TryGoBack();
                }
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("App.OnSystemBackRequested", exception);
                e.Handled = true;
            }
        }

        private static void ExtendAcrylicTitleBar()
        {
            CoreApplication.GetCurrentView().TitleBar.ExtendViewIntoTitleBar = true;
            var titleBar = ApplicationView.GetForCurrentView().TitleBar;
            titleBar.ButtonBackgroundColor = Colors.Transparent;
            titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;
            titleBar.ButtonForegroundColor = Colors.White;
            titleBar.ButtonHoverBackgroundColor = Color.FromArgb(40, 255, 255, 255);
            titleBar.ButtonPressedBackgroundColor = Color.FromArgb(70, 255, 255, 255);
        }

        private static void ConfigureServices()
        {
            var services = new ServiceCollection();
            services.AddSingleton<IAppDataPaths, WinRtAppDataPaths>();
            services.AddSingleton<IGattAccessoryClient, WinRtGattAccessoryClient>();
            services.AddSingleton<ISurfaceHidClient, WinRtSurfaceHidClient>();
            MonitoringCompositionRoot.Register(services, WinRtMonitoringComposition.Foreground);
            services.AddSingleton<IUnpairedAccessoryScanner, WinRtUnpairedAccessoryScanner>();
            services.AddSingleton<IBluetoothPairingService, WinRtBluetoothPairingService>();
            services.AddSingleton<ILiveTilesService, LiveTilesService>();
            services.AddSingleton<INotificationService, NotificationService>();
            services.AddSingleton<IUiSoundService, UiSoundService>();
            services.AddSingleton<IQuietZoneStore, WinRtQuietZoneStore>();
            services.AddSingleton<ICurrentWifiNetwork>(_ => WinRtWifiNetworkService.Shared);
            services.AddSingleton<TreasureTagAlertCoordinator>(provider =>
                NokiaGadgets.Uwp.Runtime.Services.WinRtTreasureTagBackground.CreateAlerts(
                    provider.GetRequiredService<IDeviceNotificationSettings>(),
                    new NokiaGadgets.Uwp.Services.AccessoryNotificationService.AlertToastSink(
                        provider.GetRequiredService<INotificationService>()),
                    TreasureTagAlertSource.Foreground,
                    provider.GetRequiredService<IQuietZoneStore>(),
                    provider.GetRequiredService<ICurrentWifiNetwork>()));
            services.AddSingleton<IAccessoryNotificationService, NokiaGadgets.Uwp.Services.AccessoryNotificationService>();
            services.AddSingleton<WinRtTreasureTagAlertWatcher>(provider =>
                new WinRtTreasureTagAlertWatcher(
                    provider.GetRequiredService<TreasureTagAlertCoordinator>(),
                    async () =>
                    {
                        var catalog = provider.GetRequiredService<DeviceCatalogService>();
                        return await catalog.LoadStoredDevicesAsync().ConfigureAwait(false);
                    }));
            services.AddSingleton<INfcAccessoryService, NfcAccessoryService>();
            services.AddSingleton<INavigator, NavigatorService>();
            services.AddSingleton<IDeviceStore>(provider =>
            {
                var paths = provider.GetRequiredService<IAppDataPaths>();
                return WinRtDeviceStoreFactory.Create(paths.LocalFolderPath);
            });
            services.AddSingleton<INotificationExclusionHistoryStore>(provider =>
            {
                var paths = provider.GetRequiredService<IAppDataPaths>();
                return new SqliteNotificationExclusionHistoryStore(Path.Combine(paths.LocalFolderPath, "nokia-gadgets.db"));
            });
            services.AddSingleton<ILastKnownLocationStore>(provider =>
            {
                var paths = provider.GetRequiredService<IAppDataPaths>();
                return new SqliteLastKnownLocationStore(Path.Combine(paths.LocalFolderPath, "nokia-gadgets.db"));
            });
            services.AddSingleton<ITreasureTagReminderStore>(provider =>
            {
                var paths = provider.GetRequiredService<IAppDataPaths>();
                return new SqliteTreasureTagReminderStore(Path.Combine(paths.LocalFolderPath, "nokia-gadgets.db"));
            });
            services.AddSingleton<ILocationFixSource, WinRtLocationFixSource>();
            services.AddSingleton<IReverseGeocoder>(_ => new NominatimReverseGeocoder());
            services.AddSingleton<LastKnownLocationRecorder>();
            services.AddSingleton<IDialogService, DialogService>();
            services.AddSingleton<INotificationAppIconLoader, WinRtNotificationAppIconLoader>();
            services.AddSingleton<DeviceCatalogService>();
            services.AddSingleton<IDeviceNotificationSettings, WinRtDeviceNotificationSettings>();
            services.AddSingleton<IDeviceOptionSettings, WinRtDeviceOptionSettings>();
            services.AddSingleton<ChargerBlinkWriter>(provider =>
                new ChargerBlinkWriter(provider.GetRequiredService<IGattAccessoryClient>()));
            services.AddSingleton<NokiaGadgets.Uwp.ViewModels.ShellViewModel>();
            services.AddTransient<NokiaGadgets.Uwp.ViewModels.SettingsViewModel>();
            services.AddTransient<NokiaGadgets.Uwp.ViewModels.DebugViewModel>();
            services.AddTransient<NokiaGadgets.Uwp.ViewModels.DevicesViewModel>();
            services.AddTransient<NokiaGadgets.Uwp.ViewModels.DeviceDetailViewModelFactory>();
            services.AddTransient<NokiaGadgets.Uwp.ViewModels.PreWizardViewModel>();
            services.AddTransient<NokiaGadgets.Uwp.ViewModels.WizardPageViewModel>();
            services.AddTransient<NokiaGadgets.Uwp.ViewModels.AddDeviceViewModel>();
            Services = services.BuildServiceProvider();
            RuntimeDiagnosticLog.Write("app", "start version=" + AppPackageVersion.Display);
            WinRtBluetoothRadioMonitor.Shared.Start();
            Services.GetRequiredService<ILiveTilesService>().Initialize();
            Services.GetRequiredService<INotificationService>().Initialize();
            _ = Services.GetRequiredService<INfcAccessoryService>().InitializeAsync();
        }

        private void OnNavigationFailed(object sender, NavigationFailedEventArgs e)
        {
            RuntimeExceptionLog.Write(
                "App.NavigationFailed",
                e.Exception ?? new InvalidOperationException("Failed to load Page " + e.SourcePageType.FullName));
            e.Handled = true;
        }

        private void OnSuspending(object sender, SuspendingEventArgs e)
        {
            var deferral = e.SuspendingOperation.GetDeferral();
            try
            {
                ForegroundAccessoryEvents.Stop();
                CaptureNavigationState();
            }
            catch (Exception exception)
            {
                RuntimeExceptionLog.Write("App.OnSuspending", exception);
            }
            finally
            {
                WinRtUiOpenSettings.SetOpen(false);
                deferral.Complete();
            }
        }

        internal static event EventHandler ReturnedToForeground;

        private void OnResuming(object sender, object e)
        {
            WinRtUiOpenSettings.SetOpen(true);
            SyncTreasureTagListenOwner();
            _ = StartMonitorAndSyncListenOwnerAsync();
            ReturnedToForeground?.Invoke(this, EventArgs.Empty);
        }

        private void OnEnteredBackground(object sender, EnteredBackgroundEventArgs e)
        {
            ForegroundAccessoryEvents.Stop();
            CaptureNavigationState();
            SyncTreasureTagListenOwner();
        }

        private void OnLeavingBackground(object sender, LeavingBackgroundEventArgs e)
        {
            WinRtUiOpenSettings.SetOpen(true);
            SyncTreasureTagListenOwner();
            _ = StartMonitorAndSyncListenOwnerAsync();
            ReturnedToForeground?.Invoke(this, EventArgs.Empty);
        }

        private static void CaptureNavigationState()
        {
            var shell = Window.Current == null ? null : Window.Current.Content as Frame;
            var page = shell == null ? null : shell.Content as ShellPage;
            if (page == null)
            {
                return;
            }

            page.CaptureNavigationState();
        }
    }
}
