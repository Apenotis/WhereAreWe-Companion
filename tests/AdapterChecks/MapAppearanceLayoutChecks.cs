#nullable enable
using System.IO;
using System.Windows;
using System.Windows.Controls;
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
                        var panel=(FrameworkElement)main.FindName("MapAppearancePanel");
                        var root=(FrameworkElement)main.Content;
                        var background=(ComboBox)main.FindName("BackgroundTexturePicker");
                        var floor=(ComboBox)main.FindName("FloorPatternPicker");
                        var walls=(ComboBox)main.FindName("WallPatternPicker");
                        var color=(Button)main.FindName("BackgroundButton");
                        panel.Visibility=Visibility.Visible;
                        foreach(var width in new[]{370,1080,2560})
                        {
                            var size=new Size(width,720);
                            root.Measure(size);
                            root.Arrange(new Rect(size));
                            root.UpdateLayout();
                            if(background.ActualHeight<20 || Math.Abs(background.ActualHeight-floor.ActualHeight)>1 ||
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
        Console.WriteLine("PASS DE/EN background picker and color button match map controls at 370, 1080 and 2560 DIP.");
    }
}
