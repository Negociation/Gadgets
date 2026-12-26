using NokiaGadgets.Uwp.Helpers;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class GadgetContentDialog : ContentDialog
    {
        public GadgetContentDialog()
        {
            InitializeComponent();
            GadgetDialogChrome.PrepareForShow(this);
        }
    }
}
