using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Helpers;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class ShellViewModel : Observable
    {
        private readonly INavigator _navigator;
        private string _searchQuery = string.Empty;

        public ShellViewModel(INavigator navigator)
        {
            _navigator = navigator;
        }

        public string AppTitle => UiCopy.Get(UiStringKeys.AppTitle);

        public string SearchPlaceholder => UiCopy.Get(UiStringKeys.ShellSearchPlaceholder);

        public string DevicesTitle => UiCopy.Get(UiStringKeys.ShellDevices);

        public string SettingsTitle => UiCopy.Get(UiStringKeys.ShellSettings);

        public string DebugTitle => UiCopy.Get(UiStringKeys.ShellDebug);

        public string SearchQuery
        {
            get => _searchQuery;
            set => Set(ref _searchQuery, value ?? string.Empty);
        }

        public void NavigateToSection(string tag)
        {
            if (tag == "devices")
            {
                _navigator.NavigateInShellAndClear(NavigationDestination.Devices);
                return;
            }

            if (tag == "settings")
            {
                _navigator.NavigateInShellAndClear(NavigationDestination.Settings);
                return;
            }

            if (tag == "debug")
            {
                _navigator.NavigateInShellAndClear(NavigationDestination.Debug);
            }
        }

        public bool OpenDeviceFromLaunch(string arguments)
        {
            if (string.IsNullOrWhiteSpace(arguments)
                || !arguments.StartsWith("device=", System.StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            _navigator.NavigateInShell(NavigationDestination.Device, arguments.Substring("device=".Length));
            return true;
        }
    }
}
