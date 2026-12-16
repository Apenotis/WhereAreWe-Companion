#nullable enable
using System.Reflection;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using WhereAreWe.Wpf;

internal static class NoteCardBoundsChecks
{
    internal static void Run()
    {
        Exception? error=null;
        var thread=new Thread(() =>
        {
            try
            {
                foreach ((int theme, int paper) in new[] {(0,0),(1,4),(DungeonSprites.ChiseledBronze,0)})
                    Check(theme,paper);
            }
            catch(Exception e) { error=e; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null) throw new InvalidOperationException("Note card bounds",error);
        Console.WriteLine("PASS one/two/overflow/shrink note heights and scrolling; rendered map backdrop continues under short notes for plain, parchment scroll and Meißelbronze.");
    }

    private static void Check(int theme,int paper)
    {
        const int width=520,height=270;
        var level=new LevelMap { Level=1 };
        level.Tiles.Add(0);
        level.Tiles.Add(1);
        var canvas=new MapCanvas { Map=level, ShowNotes=true, Theme=theme };
        canvas.SetDungeonFog(false);
        if (paper!=0) canvas.SetMapBackground(Color.FromRgb(193,168,122),paper);
        else if (theme==0) canvas.SetMapBackground(Color.FromRgb(145,84,169));
        var size=new Size(width,height);
        canvas.Measure(size);
        canvas.Arrange(new Rect(size));
        canvas.UpdateLayout();
        byte[] Snapshot(bool backdropOnly=false)
        {
            canvas.InvalidateVisual();
            canvas.UpdateLayout();
            var bitmap=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            if (backdropOnly)
            {
                var visual=new DrawingVisual();
                using(var dc=visual.RenderOpen()) dc.DrawDrawing(VisualTreeHelper.GetDrawing(canvas));
                bitmap.Render(visual);
            }
            else bitmap.Render(canvas);
            var px=new byte[width*height*4];
            bitmap.CopyPixels(px,width*4,0);
            return px;
        }
        bool Same(byte[] a,byte[] b,int x,int y)
        {
            int i=(y*width+x)*4;
            return a.AsSpan(i,4).SequenceEqual(b.AsSpan(i,4));
        }
        var empty=Snapshot(backdropOnly:true);
        level.Notes[0]="One note";
        var single=Snapshot();
        double one=canvas.VisibleNotePaneHeight;
        Require(one > 40 && one < height/2,$"One note should occupy a short card: {theme}, {one}.");
        Require(!Same(empty,single,16,30),"The foreground card must visibly start at its header.");
        for(int y=(int)Math.Ceiling(one)+4;y<height-5;y+=9)
            Require(Same(empty,single,16,y),$"The map backdrop below one note must match the empty canvas ({theme}, y={y}).");
        level.Notes[1]="Two notes";
        byte[] twoNotes=Snapshot();
        double two=canvas.VisibleNotePaneHeight;
        Require(two>=one+25 && two < height-2,"Two notes grow the card by the second row, not to the bottom.");
        Require(!Same(single,twoNotes,16,(int)(one+12)),"Growing the card changes its new occupied pixels.");
        level.Notes[1]=string.Join("\n",Enumerable.Repeat("Long wrapped line",100));
        _=Snapshot();
        var track=Field<Rect>(canvas,"noteScrollTrack");
        var thumb=Field<Rect>(canvas,"noteScrollThumb");
        Require(canvas.VisibleNotePaneHeight<=height-1 && !track.IsEmpty && !thumb.IsEmpty &&
            thumb.Height < track.Height && track.Bottom<height,"Long notes should use a bounded, functional scrollbar.");
        typeof(MapCanvas).GetField("noteScrollGrab",BindingFlags.Instance|BindingFlags.NonPublic)!
            .SetValue(canvas,thumb.Height/2);
        typeof(MapCanvas).GetMethod("DragNoteScroll",BindingFlags.Instance|BindingFlags.NonPublic)!
            .Invoke(canvas,[track.Bottom-thumb.Height/2]);
        Require(Field<double>(canvas,"noteOffset")>0,"The scrollbar must reach below the first screen.");
        level.Notes.Remove(1);
        var shrunk=Snapshot();
        Require(canvas.VisibleNotePaneHeight==one && Field<double>(canvas,"noteOffset")==0 &&
            Field<Rect>(canvas,"noteScrollTrack").IsEmpty,"Removing overflow should shrink the card and reset the scroll position.");
        Require(Same(single,shrunk,16,(int)(one+25)),"Shrinking the card must restore the unchanged backdrop below it.");
        level.Notes.Clear();
        _=Snapshot();
        Require(canvas.VisibleNotePaneHeight==0 && Field<DrawingVisual>(canvas,"notesVisual").ContentBounds.IsEmpty,
            "Deleting the last note removes its foreground card.");
    }

    private static T Field<T>(MapCanvas canvas,string name) =>
        (T)typeof(MapCanvas).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic)!.GetValue(canvas)!;
    private static void Require(bool condition,string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
