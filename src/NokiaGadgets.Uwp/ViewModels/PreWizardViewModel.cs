using System.Threading.Tasks;
using NokiaGadgets.Core;
using NokiaGadgets.Uwp.Services;

namespace NokiaGadgets.Uwp.ViewModels
{
    public sealed class PreWizardViewModel : Observable
    {
        private readonly INavigator _navigator;
        private string _address = string.Empty;
        private bool _leaving;

        public PreWizardViewModel(INavigator navigator)
        {
            _navigator = navigator;
        }

        public string Address => _address;

        public async Task<bool> ActivateAsync(string address)
        {
            _leaving = false;
            _address = address ?? string.Empty;
            if (string.IsNullOrWhiteSpace(_address))
            {
                _navigator.NavigateAndClear(RootShellNavigation.AfterLeavingWizard());
                return false;
            }

            await Task.Delay(PreWizardLayout.HoldMilliseconds);
            return !_leaving;
        }

        public void LeaveForWizard()
        {
            if (_leaving || string.IsNullOrWhiteSpace(_address))
            {
                return;
            }

            _navigator.NavigateAndClear(RootShellNavigation.AfterPreWizard(), _address);
        }

        public void Cancel()
        {
            _leaving = true;
        }
    }
}
