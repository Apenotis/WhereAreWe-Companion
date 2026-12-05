#nullable enable
using System.Windows;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

internal static partial class DungeonSprites
{
    private static ImageSource BuildQuillIcon(string key,Sprite variant)
    {
        string? texture=key switch
        {
            "chest" or "door" or "plate" => key,
            "stairs-up" or "stairs-down" => "stairs",
            _ => null
        };
        if(texture==null)return BuildSilverVaultIcon(key,variant,quill:true);
        var source=ReferenceMapAssets.Original("quill-"+texture);
        var group=new DrawingGroup();
        using(var dc=group.Open())
        {
            dc.DrawGeometry(Brushes.Transparent,null,Frame);
            double largest=texture=="plate"?19:22;
            double scale=largest/Math.Max(source.PixelWidth,source.PixelHeight);
            double width=source.PixelWidth*scale,height=source.PixelHeight*scale;
            if(key=="stairs-down")dc.PushTransform(new ScaleTransform(1,-1,12,12));
            dc.DrawImage(source,new Rect(12-width/2,12-height/2,width,height));
            if(key=="stairs-down")dc.Pop();
        }
        group.Freeze();
        var result=new DrawingImage(group);
        result.Freeze();
        return result;
    }
}
