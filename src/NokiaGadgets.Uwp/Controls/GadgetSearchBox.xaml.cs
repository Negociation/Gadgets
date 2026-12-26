using Windows.Foundation;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Controls
{
    public sealed partial class GadgetSearchBox : UserControl
    {
        public static readonly DependencyProperty PlaceholderTextProperty = DependencyProperty.Register(
            nameof(PlaceholderText),
            typeof(string),
            typeof(GadgetSearchBox),
            new PropertyMetadata(string.Empty, OnPlaceholderTextChanged));

        public GadgetSearchBox()
        {
            InitializeComponent();
            QueryBox.PlaceholderText = PlaceholderText ?? string.Empty;
        }

        public event TypedEventHandler<AutoSuggestBox, AutoSuggestBoxTextChangedEventArgs> QueryChanged;

        public string PlaceholderText
        {
            get { return (string)GetValue(PlaceholderTextProperty); }
            set { SetValue(PlaceholderTextProperty, value); }
        }

        public string QueryText
        {
            get { return QueryBox.Text ?? string.Empty; }
        }

        public void SetQuery(string query)
        {
            QueryBox.Text = query ?? string.Empty;
        }

        public void FocusQuery()
        {
            QueryBox.Focus(FocusState.Programmatic);
        }

        private static void OnPlaceholderTextChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var control = sender as GadgetSearchBox;
            if (control == null || control.QueryBox == null)
            {
                return;
            }

            control.QueryBox.PlaceholderText = control.PlaceholderText ?? string.Empty;
        }

        private void QueryBox_TextChanged(AutoSuggestBox sender, AutoSuggestBoxTextChangedEventArgs args)
        {
            QueryChanged?.Invoke(sender, args);
        }
    }
}
