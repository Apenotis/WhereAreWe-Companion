#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    // Match the preview's wood, brass and stone while keeping the same sprite slots
    // and respecting the user's independent symbol choices.
    private static ImageSource? BuildSandstoneIcon(string key)
    {
        if (key is not ("door" or "door-open" or "chest" or "stairs-up" or "stairs-down"))
            return null;
        var group=new DrawingGroup();
        using(var dc=group.Open())
        {
            dc.DrawGeometry(Brushes.Transparent,null,Frame);
            void Plate(string path,string top,string bottom,string rim="#32231a",double width=1.15)
            {
                var gradient=new LinearGradientBrush((Color)ColorConverter.ConvertFromString(top),
                    (Color)ColorConverter.ConvertFromString(bottom),new Point(.17,0),new Point(.83,1));
                gradient.Freeze();
                dc.DrawGeometry(gradient,Pen(Solid(rim),width),FrozenGeometry(path));
            }
            void Etch(string path,string color,double width=.72)=>
                dc.DrawGeometry(null,Pen(Solid(color),width),FrozenGeometry(path));
            if (key is "door" or "door-open")
            {
                Plate("M3,21V10C3,5.6 7.3,2 12,2C16.7,2 21,5.6 21,10V21H18.8V10.4C18.8,7.1 15.9,4.6 12,4.6C8.1,4.6 5.2,7.1 5.2,10.4V21Z","#d6ae77","#6e441f");
                Etch("M4.6,10Q4.6,5 12,3Q16.2,3.2 19.2,7.3","#efc889");
                if(key=="door")
                {
                    Plate("M5.2,20.8V10.4C5.2,7.1 8.1,4.6 12,4.6C15.9,4.6 18.8,7.1 18.8,10.4V20.8Z","#ac763d","#633817");
                    Etch("M7.9,7V20 M11.4,5.3V20 M14.8,6V20","#4f2e16",.82);
                    Etch("M8.8,8V18.5 M12.3,6.2V19.3 M15.7,7.3V12","#c48b51",.65);
                    dc.DrawEllipse(Solid("#edbd59"),Pen(Solid("#3d2411"),.56),new Point(16.6,13.8),1.52,1.52);
                    dc.DrawEllipse(Solid("#ffe2a0"),null,new Point(16.2,13.4),.52,.52);
                }
                else
                {
                    Plate("M5.4,9.1L9.1,7.1V18.5L5.4,21Z","#a76e35","#613617");
                    Etch("M7.4,10.3V17.7 M11,19.5H18","#d2a372");
                }
            }
            else if(key=="chest")
            {
                Plate("M2.3,10.2L3.7,5.6Q5,3.9 7,3.8H17Q19.1,4 20.3,5.6L21.7,10.2V19.1L20.2,21H3.9L2.3,19.1Z","#bb843d","#704018");
                Plate("M2.8,11.3H21.2V18.8L19.9,20.3H4.1L2.8,18.8Z","#a26b30","#583112","#482b16",.72);
                Etch("M4,7.1H20 M4,15.2H20","#573315",.62);
                Etch("M4.4,4.8H19.6 M3.1,10.5H20.9 M3.3,18.7H20.7 M6.4,5V19 M17.6,5V19","#dba557",1.14);
                Plate("M9.8,9.5H14.2V14.6H9.8Z","#ffe39a","#bf7f29","#5a3316",.65);
                Etch("M12,11.3V12.8","#623714",.92);
            }
            else
            {
                bool down=key=="stairs-down";
                if(down)dc.PushTransform(new ScaleTransform(-1,1,12,12));
                Plate("M2.2,20.6V15H7.4V10H12.6V5H17.7V2.6H21.5V20.6Z","#d8b484","#826142","#48311f",1.1);
                Etch("M3.3,16H8.5V11H13.8V6.2H18.8V3.8","#f4d8ac",.9);
                Etch("M3.4,18.9H11V14H16V9H20","#67492f",.8);
                if(down)dc.Pop();
            }
        }
        group.Freeze();
        var image=new DrawingImage(group);
        image.Freeze();
        return image;

        static Brush Solid(string color)=>Paint((Color)ColorConverter.ConvertFromString(color));
    }
}
