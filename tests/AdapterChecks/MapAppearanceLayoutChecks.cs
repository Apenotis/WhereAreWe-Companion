#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using WhereAreWe.Wpf;

internal static class MapAppearanceLayoutChecks
{
    internal static void Run()
    {
        Exception? error=null;
        var thread=new Thread(()=>{
            try
            {
                foreach(bool english in new[]{false,true})
                {
                    var path=Path.Combine(Path.GetTempPath(),"MapperAppearance-"+Guid.NewGuid(),"settings.json");
                    Directory.CreateDirectory(Path.GetDirectoryName(path)!);
                    File.WriteAllText(path,english?"{\"EnglishUi\":true}":"{\"EnglishUi\":false}");
                    var main=new MainWindow(path,isolatedProfile:true);
                    try
                    {
                        var drawer=(VerticalDrawer)main.FindName("MapAppearanceDrawer");
                        var root=(FrameworkElement)main.Content;
                        var background=(ComboBox)main.FindName("BackgroundTexturePicker");
                        var floor=(ComboBox)main.FindName("FloorPatternPicker");
                        var walls=(ComboBox)main.FindName("WallPatternPicker");
                        var color=(Button)main.FindName("BackgroundButton");
                        var settingsButton=(Button)main.FindName("MapAppearanceButton");
                        if(!settingsButton.Content.ToString()!.Contains(english?"Settings":"Einstellungen"))
                            throw new InvalidOperationException("The central Settings button is missing.");
                        var section=(Expander)main.FindName("AdvancedMapSettings");
                        if(section.IsExpanded)
                            throw new InvalidOperationException("Map details should initially be collapsed.");
                        settingsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if(!drawer.Expanded)
                            throw new InvalidOperationException("Settings did not open.");
                        if(main.FindName("SettingsWorkshopButton") != null)
                            throw new InvalidOperationException("The secondary toolbox launcher should be gone.");
                        var general=(WrapPanel)((ComboBox)main.FindName("UiLanguagePicker")).Parent;
                        foreach(var name in new[]{"UiLanguagePicker","NotesButton","LayoutButton","PinButton"})
                            if(!general.Children.Contains((UIElement)main.FindName(name)))
                                throw new InvalidOperationException("Not in central settings: "+name);
                        var mapSettings=(StackPanel)main.FindName("MapSettingsContent");
                        var parking=(StackPanel)main.FindName("MapSettingsParking");
                        if(!parking.Children.Contains(mapSettings))
                            throw new InvalidOperationException("Map controls have a duplicate or visible home outside the toolbox.");
                        settingsButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        ((Button)main.FindName("DemoButton")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        var rail=(StackPanel)main.FindName("MarkerToolList");
                        var launch=rail.Children.OfType<Button>().Single(b =>
                            AutomationProperties.GetName(b) == (english ? "Open toolbox" : "Werkzeugkasten öffnen"));
                        launch.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if(parking.Children.Contains(mapSettings) ||
                           ((Grid)main.FindName("WorkshopHost")).Visibility != Visibility.Visible)
                            throw new InvalidOperationException("The right rail did not open the sole Themes page.");
                        var initial=new Size(1080,720);
                        root.Measure(initial);
                        root.Arrange(new Rect(initial));
                        root.UpdateLayout();
                        var scroll=Find<ScrollViewer>(root,"WorkshopMapSettingsScroll");
                        var chosen=Find<Button>(root,"WorkshopWholeTheme_7");
                        var apply=Find<Button>(root,"WorkshopWholeThemeApply");
                        chosen.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if(((MapCanvas)main.FindName("Overview")).Theme == 7)
                            throw new InvalidOperationException("Selecting a theme should preview it, not commit it.");
                        apply.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                        if(((MapCanvas)main.FindName("Overview")).Theme != 7)
                            throw new InvalidOperationException("Applying the selected theme did not update the actual map.");
                        section.IsExpanded=true;
                        foreach(var width in new[]{275,370,1080,2560})
                        {
                            var size=new Size(width,720);
                            root.Measure(size);
                            root.Arrange(new Rect(size));
                            root.UpdateLayout();
                            var field=Find<Border>(root,"WorkshopThemeField_5");
                            var samples=(Viewbox)field.Child;
                            var grid=(System.Windows.Controls.Primitives.UniformGrid)samples.Child;
                            var firstIcon=(Image)grid.Children[0];
                            var iconScale=firstIcon.TransformToAncestor(field).TransformBounds(
                                new Rect(0,0,firstIcon.ActualWidth,firstIcon.ActualHeight));
                            var gallery=Find<System.Windows.Controls.Primitives.UniformGrid>(root,"WorkshopThemeGallery");
                            if((width==275 && (gallery.Columns!=1 || grid.Columns!=4)) ||
                               (width==2560 && (gallery.Columns!=2 || grid.Columns!=8)) ||
                               iconScale.Width < 20 || iconScale.Left < 0 || iconScale.Right > field.ActualWidth + .5)
                                throw new InvalidOperationException($"Theme cards do not fit their viewport at {width} DIP.");
                            var all=Find<Button>(root,"WorkshopThemeShowAll");
                            all.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            root.UpdateLayout();
                            var expanded=Find<Border>(root,"WorkshopThemePreview");
                            foreach(var id in new[]{"WorkshopThemeMapIcons","WorkshopThemeToolIcons"})
                            {
                                var icons=Find<WrapPanel>(expanded,id);
                                var first=(FrameworkElement)icons.Children[0];
                                var second=(FrameworkElement)icons.Children[1];
                                var last=(FrameworkElement)icons.Children[^1];
                                var end=last.TranslatePoint(new Point(last.ActualWidth,last.ActualHeight),icons);
                                var a=first.TranslatePoint(new Point(),icons);
                                var b=second.TranslatePoint(new Point(),icons);
                                if(end.X > icons.ActualWidth + .75 || a.X < 0 || end.Y < 55 ||
                                   (width == 275 && b.Y <= a.Y) || (width >= 1080 && Math.Abs(b.Y-a.Y) > .75))
                                    throw new InvalidOperationException($"Expanded symbols must wrap cleanly at {width} DIP.");
                            }
                            all.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                            root.UpdateLayout();
                            if(scroll.ScrollableWidth > 1 || background.ActualHeight<20 || Math.Abs(background.ActualHeight-floor.ActualHeight)>1 ||
                               Math.Abs(background.ActualHeight-walls.ActualHeight)>1 ||
                               Math.Abs(background.ActualHeight-color.ActualHeight)>1 ||
                               Math.Abs(background.ActualWidth-floor.ActualWidth)>1)
                                throw new InvalidOperationException($"Background sizing differs at {width} DIP: walls {walls.ActualHeight}, floor {floor.ActualHeight}, background {background.ActualHeight}, color {color.ActualHeight}.");
                        }
                    }
                    finally{ main.Close(); }
                }
            }
            catch(Exception e){error=e;}
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();thread.Join();
        if(error!=null)throw new InvalidOperationException("Map appearance layout failed",error);
        Console.WriteLine("PASS DE/EN right rail opens the only Themes page; select/apply and map detail layout at 275, 370, 1080 and 2560 DIP.");
    }

    private static T Find<T>(DependencyObject root,string id) where T:DependencyObject
    {
        return Descendants(root).OfType<T>().Single(x=>AutomationProperties.GetAutomationId(x)==id);
        static IEnumerable<DependencyObject> Descendants(DependencyObject current)
        {
            yield return current;
            for(int i=0;i<VisualTreeHelper.GetChildrenCount(current);i++)
                foreach(var child in Descendants(VisualTreeHelper.GetChild(current,i))) yield return child;
        }
    }
}
