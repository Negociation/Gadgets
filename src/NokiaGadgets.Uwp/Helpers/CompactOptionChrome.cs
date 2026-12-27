using NokiaGadgets.Core;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;

namespace NokiaGadgets.Uwp.Helpers
{
    internal static class CompactOptionChrome
    {
        public static double ResolveWindowWidth(FrameworkElement element)
        {
            if (Window.Current != null && Window.Current.Bounds.Width > 0)
            {
                return Window.Current.Bounds.Width;
            }

            return element == null ? 0 : element.ActualWidth;
        }

        public static void ApplyToggleLabels(ToggleSwitch toggle, bool hideToggleLabels, string onContent, string offContent)
        {
            if (toggle == null)
            {
                return;
            }

            toggle.OnContent = hideToggleLabels ? string.Empty : onContent;
            toggle.OffContent = hideToggleLabels ? string.Empty : offContent;
        }

        public static void StackControlBelowCopy(
            FrameworkElement description,
            FrameworkElement control,
            bool stackControl)
        {
            StackChoiceBelowCopy(description, control, stackControl);
            if (control != null && !stackControl)
            {
                control.MinWidth = 0;
            }
        }

        public static void StackChoiceBelowCopy(
            FrameworkElement description,
            FrameworkElement choice,
            bool stackChoice)
        {
            if (description == null || choice == null)
            {
                return;
            }

            if (stackChoice)
            {
                description.SetValue(Grid.ColumnSpanProperty, 2);
                description.Margin = new Thickness(0, 4, 0, 0);
                choice.SetValue(Grid.RowProperty, 2);
                choice.SetValue(Grid.ColumnProperty, 0);
                choice.SetValue(Grid.ColumnSpanProperty, 2);
                choice.HorizontalAlignment = HorizontalAlignment.Stretch;
                choice.Margin = new Thickness(0, 12, 0, 0);
                choice.MinWidth = 0;
                return;
            }

            description.SetValue(Grid.ColumnSpanProperty, 1);
            description.Margin = new Thickness(0, 4, 12, 0);
            choice.SetValue(Grid.RowProperty, 1);
            choice.SetValue(Grid.ColumnProperty, 1);
            choice.SetValue(Grid.ColumnSpanProperty, 1);
            choice.HorizontalAlignment = HorizontalAlignment.Right;
            choice.Margin = new Thickness(0);
            choice.MinWidth = 180;
        }
    }
}
