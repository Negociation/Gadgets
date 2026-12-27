using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Runtime.Services;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class SettingsViewModel : Observable
    {
        private readonly INotificationService _notifications;
        private bool _activating;
        private bool _backgroundEnabled;
        private bool _autoWizardEnabled;
        private bool _tileLocationPreviewEnabled;
        private bool _modernGadgetsEnabled;
        private bool _backgroundBusy;
        private bool _autoWizardBusy;
        private bool _languageBusy;
        private AppLanguageOption _selectedLanguage;

        public SettingsViewModel(INotificationService notifications)
        {
            _notifications = notifications;
            LanguageOptions = new ObservableCollection<AppLanguageOption>();
        }

        public ObservableCollection<AppLanguageOption> LanguageOptions { get; }

        public string SettingsTitle => UiCopy.Get(UiStringKeys.SettingsTitle);

        public string BackgroundTitle => UiCopy.Get(UiStringKeys.SettingsBackgroundTitle);

        public string BackgroundDescription => UiCopy.Get(UiStringKeys.SettingsBackgroundDescription);

        public string AutoWizardTitle => UiCopy.Get(UiStringKeys.SettingsAutoWizardTitle);

        public string AutoWizardDescription => UiCopy.Get(UiStringKeys.SettingsAutoWizardDescription);

        public string TileLocationPreviewTitle => UiCopy.Get(UiStringKeys.SettingsTileLocationPreviewTitle);

        public string TileLocationPreviewDescription => UiCopy.Get(UiStringKeys.SettingsTileLocationPreviewDescription);

        public string ModernGadgetsTitle => ModernGadgetsPreference.Title;

        public string ModernGadgetsDescription
        {
            get
            {
                var status = DeviceHubTriggerRegistration.ReadStatus();
                if (_modernGadgetsEnabled
                    && (status.StartsWith("error:", StringComparison.Ordinal) || status == "unavailable"))
                {
                    return ModernGadgetsPreference.Description
                        + " Não foi possível registrar as notificações imediatas: " + status;
                }

                return ModernGadgetsPreference.Description;
            }
        }

        public bool ShowsModernGadgetsToggle => !DevicePlatform.IsDesktop;

        public string LanguageTitle => UiCopy.Get(UiStringKeys.SettingsLanguageTitle);

        public string LanguageDescription => UiCopy.Get(UiStringKeys.SettingsLanguageDescription);

        public string AboutTitle => UiCopy.Get(UiStringKeys.SettingsAbout);

        public string AppName => UiCopy.Get(UiStringKeys.AppTitle);

        public string VersionText => UiCopy.Format(UiStringKeys.SettingsVersion, AppPackageVersion.Display);

        public string AboutBody1 => UiCopy.Get(UiStringKeys.SettingsAboutBody1);

        public string AboutBody2 => UiCopy.Get(UiStringKeys.SettingsAboutBody2);

        public string OnContent => UiCopy.Get(UiStringKeys.SettingsOn);

        public string OffContent => UiCopy.Get(UiStringKeys.SettingsOff);

        public bool BackgroundEnabled
        {
            get => _backgroundEnabled;
            set
            {
                if (_activating || _backgroundEnabled == value)
                {
                    Set(ref _backgroundEnabled, value);
                    return;
                }

                Set(ref _backgroundEnabled, value);
                _ = SetBackgroundAsync(value);
            }
        }

        public bool AutoWizardEnabled
        {
            get => _autoWizardEnabled;
            set
            {
                if (_activating || _autoWizardEnabled == value)
                {
                    Set(ref _autoWizardEnabled, value);
                    return;
                }

                Set(ref _autoWizardEnabled, value);
                _ = SetAutoWizardAsync(value);
            }
        }

        public bool TileLocationPreviewEnabled
        {
            get => _tileLocationPreviewEnabled;
            set
            {
                if (_activating || _tileLocationPreviewEnabled == value)
                {
                    Set(ref _tileLocationPreviewEnabled, value);
                    return;
                }

                Set(ref _tileLocationPreviewEnabled, value);
                WinRtTileLocationPreviewSettings.SetEnabled(value);
            }
        }

        public bool ModernGadgetsEnabled
        {
            get => _modernGadgetsEnabled;
            set
            {
                if (_activating || _modernGadgetsEnabled == value)
                {
                    Set(ref _modernGadgetsEnabled, value);
                    return;
                }

                Set(ref _modernGadgetsEnabled, value);
                WinRtModernGadgetsSettings.SetEnabled(value);
                DeviceHubTriggerRegistration.Synchronize(
                    value && WinRtBackgroundExecutionSettings.IsEnabled());
                OnPropertyChanged(nameof(ModernGadgetsDescription));
            }
        }

        public AppLanguageOption SelectedLanguage
        {
            get => _selectedLanguage;
            set
            {
                if (value == null || _activating)
                {
                    Set(ref _selectedLanguage, value);
                    return;
                }

                if (_selectedLanguage != null
                    && string.Equals(_selectedLanguage.Tag, value.Tag, StringComparison.OrdinalIgnoreCase))
                {
                    Set(ref _selectedLanguage, value);
                    return;
                }

                Set(ref _selectedLanguage, value);
                _ = SetLanguageAsync(value);
            }
        }

        public bool BackgroundBusy
        {
            get => _backgroundBusy;
            private set
            {
                if (Set(ref _backgroundBusy, value))
                {
                    OnPropertyChanged(nameof(BackgroundEnabledControl));
                }
            }
        }

        public bool AutoWizardBusy
        {
            get => _autoWizardBusy;
            private set
            {
                if (Set(ref _autoWizardBusy, value))
                {
                    OnPropertyChanged(nameof(AutoWizardEnabledControl));
                }
            }
        }

        public bool LanguageBusy
        {
            get => _languageBusy;
            private set
            {
                if (Set(ref _languageBusy, value))
                {
                    OnPropertyChanged(nameof(LanguageEnabledControl));
                }
            }
        }

        public bool BackgroundEnabledControl => !BackgroundBusy;

        public bool AutoWizardEnabledControl => !AutoWizardBusy;

        public bool LanguageEnabledControl => !LanguageBusy;

        public void Activate()
        {
            _activating = true;
            BackgroundEnabled = WinRtBackgroundExecutionSettings.IsEnabled();
            AutoWizardEnabled = WinRtAutoWizardSettings.IsEnabled();
            TileLocationPreviewEnabled = WinRtTileLocationPreviewSettings.IsEnabled();
            ModernGadgetsEnabled = WinRtModernGadgetsSettings.IsEnabled();
            LanguageOptions.Clear();
            LanguageOptions.Add(new AppLanguageOption(string.Empty, UiCopy.Get(UiStringKeys.SettingsLanguageSystem)));
            foreach (var option in AppLanguageCatalog.Supported)
            {
                LanguageOptions.Add(option);
            }

            SelectedLanguage = FindLanguage(WinRtAppLanguageSettings.Read());
            _activating = false;
        }

        private AppLanguageOption FindLanguage(string tag)
        {
            foreach (var item in LanguageOptions)
            {
                if (string.Equals(item.Tag, tag ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                {
                    return item;
                }
            }

            return LanguageOptions.Count == 0 ? null : LanguageOptions[0];
        }

        private async Task SetBackgroundAsync(bool enabled)
        {
            BackgroundBusy = true;
            try
            {
                var applied = await AccessoryMonitorHost.SetEnabledAsync(enabled);
                _activating = true;
                BackgroundEnabled = applied && WinRtBackgroundExecutionSettings.IsEnabled();
                _activating = false;
            }
            catch (Exception)
            {
                _activating = true;
                BackgroundEnabled = WinRtBackgroundExecutionSettings.IsEnabled();
                _activating = false;
            }
            finally
            {
                BackgroundBusy = false;
            }
        }

        private async Task SetAutoWizardAsync(bool enabled)
        {
            AutoWizardBusy = true;
            try
            {
                await AccessoryMonitorHost.SetAutoWizardEnabledAsync(enabled);
                _activating = true;
                AutoWizardEnabled = WinRtAutoWizardSettings.IsEnabled();
                _activating = false;
            }
            catch (Exception)
            {
                _activating = true;
                AutoWizardEnabled = WinRtAutoWizardSettings.IsEnabled();
                _activating = false;
            }
            finally
            {
                AutoWizardBusy = false;
            }
        }

        private async Task SetLanguageAsync(AppLanguageOption selected)
        {
            LanguageBusy = true;
            try
            {
                await LanguageChangeService.ApplyAsync(selected.Tag, _notifications);
            }
            catch (Exception)
            {
                Activate();
            }
            finally
            {
                LanguageBusy = false;
            }
        }
    }
}
