#nullable enable
using System.Windows;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private MapperInfoWindow? mapperInfo;

    private void OpenMapperInfo(object sender, RoutedEventArgs e)
    {
        if (mapperInfo != null)
        {
            RestoreHelpWindow(mapperInfo);
            return;
        }

        var window = new MapperInfoWindow(settings.EnglishUi) { Owner = this };
        mapperInfo = window;
        window.Closed += (_, _) => mapperInfo = null;
        window.Show();
    }
}
