using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

// Common chrome for game guides, references, catalogs and the general help.
internal abstract class CompanionHelpWindow : Window
{
    protected CompanionHelpWindow()
    {
        Resources.MergedDictionaries.Add(new ResourceDictionary
        {
            Source = new Uri("/WhereAreWe.Wpf;component/CompanionHelpTheme.xaml", UriKind.Relative)
        });
        Background = ReferenceMapAssets.MapperShell;
        Foreground = (Brush)Resources["HelpText"];
        FontFamily = new FontFamily("Segoe UI");
        FontSize = 14;
    }
}
