using NokiaGadgets.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Markup;

namespace NokiaGadgets.Uwp.Controls
{
    [ContentProperty(Name = "Body")]
    public sealed partial class ExpandableBox : UserControl
    {
        public ExpandableBox()
        {
            InitializeComponent();
            Loaded += ExpandableBox_Loaded;
        }

        public string Title
        {
            get { return (string)GetValue(TitleProperty); }
            set { SetValue(TitleProperty, value); }
        }

        public static readonly DependencyProperty TitleProperty =
            DependencyProperty.Register(nameof(Title), typeof(string), typeof(ExpandableBox), new PropertyMetadata(string.Empty, OnChromeChanged));

        public string IconGlyph
        {
            get { return (string)GetValue(IconGlyphProperty); }
            set { SetValue(IconGlyphProperty, value); }
        }

        public static readonly DependencyProperty IconGlyphProperty =
            DependencyProperty.Register(nameof(IconGlyph), typeof(string), typeof(ExpandableBox), new PropertyMetadata("\uE774", OnChromeChanged));

        public object Body
        {
            get { return GetValue(BodyProperty); }
            set { SetValue(BodyProperty, value); }
        }

        public static readonly DependencyProperty BodyProperty =
            DependencyProperty.Register(nameof(Body), typeof(object), typeof(ExpandableBox), new PropertyMetadata(null, OnBodyChanged));

        public bool IsExpanded
        {
            get { return (bool)GetValue(IsExpandedProperty); }
            set { SetValue(IsExpandedProperty, value); }
        }

        public static readonly DependencyProperty IsExpandedProperty =
            DependencyProperty.Register(nameof(IsExpanded), typeof(bool), typeof(ExpandableBox), new PropertyMetadata(true, OnExpandedChanged));

        public event RoutedEventHandler ExpandedChanged;

        private void ExpandableBox_Loaded(object sender, RoutedEventArgs e)
        {
            ApplyChrome();
            ApplyExpandedState();
        }

        private void HeaderButton_Click(object sender, RoutedEventArgs e)
        {
            IsExpanded = !IsExpanded;
        }

        private static void OnChromeChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            ((ExpandableBox)sender).ApplyChrome();
        }

        private static void OnBodyChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            ((ExpandableBox)sender).BodyPresenter.Content = args.NewValue;
        }

        private static void OnExpandedChanged(DependencyObject sender, DependencyPropertyChangedEventArgs args)
        {
            var box = (ExpandableBox)sender;
            box.ApplyExpandedState();
            box.ExpandedChanged?.Invoke(box, new RoutedEventArgs());
        }

        private void ApplyChrome()
        {
            if (TitleBlock == null)
            {
                return;
            }

            TitleBlock.Text = Title ?? string.Empty;
            IconBlock.Text = string.IsNullOrWhiteSpace(IconGlyph) ? "\uE774" : IconGlyph;
            IconBlock.Visibility = string.IsNullOrWhiteSpace(IconBlock.Text) ? Visibility.Collapsed : Visibility.Visible;
        }

        private void ApplyExpandedState()
        {
            if (BodyPresenter == null)
            {
                return;
            }

            var showsSeparator = ExpandableBoxLayout.ShowsHeaderSeparator(IsExpanded);
            HeaderSeparator.Height = ExpandableBoxLayout.SeparatorThickness;
            HeaderSeparator.Margin = new Thickness(ExpandableBoxLayout.SeparatorHorizontalInset, 0, ExpandableBoxLayout.SeparatorHorizontalInset, 0);
            HeaderSeparator.Visibility = showsSeparator ? Visibility.Visible : Visibility.Collapsed;
            BodyPresenter.Visibility = IsExpanded ? Visibility.Visible : Visibility.Collapsed;
            ChevronBlock.Text = IsExpanded ? "\uE70E" : "\uE70D";
        }
    }
}
