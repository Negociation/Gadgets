namespace NokiaGadgets.Uwp.Services
{
    /// <summary>
    /// Root + shell navigation. Root hosts AppShell, Pre-Wizard and the full-screen Wizard.
    /// Shell frame hosts Devices / Settings / Device inside AppShell.
    /// </summary>
    public interface INavigator
    {
        void AttachRootFrame(object frame);

        void Navigate(string destination, object parameter = null);

        void Navigate(NokiaGadgets.Core.NavigationDestination destination, object parameter = null);

        void NavigateAndClear(string destination, object parameter = null);

        void NavigateAndClear(NokiaGadgets.Core.NavigationDestination destination, object parameter = null);

        void GoBack();

        bool CanGoBack { get; }

        void ClearBackStack();

        void AttachShellFrame(object frame);

        void NavigateInShell(string destination, object parameter = null);

        void NavigateInShell(NokiaGadgets.Core.NavigationDestination destination, object parameter = null);

        void NavigateInShellAndClear(string destination, object parameter = null);

        void NavigateInShellAndClear(NokiaGadgets.Core.NavigationDestination destination, object parameter = null);

        void GoBackInShell();

        bool CanGoBackInShell { get; }
    }

    public interface IBackNavigator
    {
        bool TryGoBack();
    }
}
