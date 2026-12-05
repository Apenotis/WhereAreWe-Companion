#nullable enable
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WhereAreWe.Wpf;

public sealed partial class MapCanvas
{
    private readonly ContainerVisual notePaneHost=new();
    private readonly ContainerVisual notePaneSlide=new();
    private readonly TranslateTransform notePaneTranslation=new();
    private readonly RectangleGeometry notePaneShape=new(new Rect(),7,7);
    private bool notePaneOpen;
    private double notePaneTargetHeight, notePaneTargetWidth;
    private long notePaneRevision;
    internal double VisibleNotePaneHeight => notePaneOpen ? notePaneShape.Rect.Height : 0;
    internal double VisibleNotePaneBottom => notePaneTargetWidth > 0 &&
        notePaneTranslation.X + notePaneTargetWidth > 8 ? notePaneShape.Rect.Bottom : 0;
    internal double NotePaneDockWidth => notePaneTargetWidth > 0 ? notePaneTargetWidth + 4 : 0;
    internal event Action? NotePaneGeometryChanged;
    private bool NotesOnScreen => notePaneOpen && Math.Abs(notePaneTranslation.X)<.5;

    private static readonly Pen NotePaneDarkRim=Stroke(Tint(120,126,158,168),1);
    private static readonly Pen NotePanePaperRim=Stroke(Tint(150,205,158,98),1);
    private static readonly Brush NoteCardDark=Tint(226,19,29,37);
    private static readonly Brush NoteCardPaper=Tint(226,46,34,25);
    private static readonly Pen NoteJournalRim=Stroke(Tint(192,180,146,101),2);
    private static readonly Pen NoteJournalPaperRim=Stroke(Tint(208,206,164,101),2);
    private static readonly Brush NoteJournalBrass=Tint(220,193,158,108);
    private static readonly Pen NoteJournalHairline=Stroke(Tint(115,183,148,101),1);
    private static readonly Pen NoteCategoryHairline=Stroke(Tint(105,193,158,108),1);
    private static readonly Pen NoteFittingEdge=Stroke(Ink(163,128,80),1.15);
    private static readonly Brush NoteFittingMetal=JournalMetal(false);
    private static readonly Brush NoteFittingRivet=JournalMetal(true);
    private static readonly Geometry NoteFittingPlate=FrozenNoteGeometry(
        "M 1,20 L 1,7 Q 1,1 7,1 L 25,1 L 20,5 Q 17,5 15,8 Q 11,9 10,14 Q 7,14 5,17 Z");
    private static readonly Geometry NoteFittingBevel=FrozenNoteGeometry(
        "M 3,16 L 3,7 Q 3,3 7,3 L 20,3 M 8,14 Q 10,9 14,7");
    internal double NoteSearchInset => NotePaneWidth >= 140 ? 50 : 33;

    private static Geometry FrozenNoteGeometry(string path)
    {
        var geometry=Geometry.Parse(path);
        geometry.Freeze();
        return geometry;
    }

    private static Brush JournalMetal(bool rivet)
    {
        GradientBrush brush = rivet
            ? new RadialGradientBrush(Color.FromRgb(242,211,149),Color.FromRgb(91,62,33))
                { GradientOrigin=new Point(.32,.23) }
            : new LinearGradientBrush(Color.FromRgb(121,93,61),Color.FromRgb(40,32,28),55);
        brush.Freeze();
        return brush;
    }

    private void DrawNotePaneOrnaments(DrawingContext dc)
    {
        // The rim shares the animated clip geometry. The inward half of the stroke
        // stays visible, keeping the outer edge crisp without advancing past the notes.
        dc.DrawGeometry(null,Parchment ? NoteJournalPaperRim : NoteJournalRim,notePaneShape);
        double right=noteWidth-14, center=(noteWidth-4)/2;
        // Cut metal corner plates with a beveled inner edge and a raised rivet.
        double scale=noteWidth>=140 ? 1 : .65;
        foreach (var (x,direction) in new[] { (0d,1d),(noteWidth-4,-1d) })
        {
            dc.PushTransform(new MatrixTransform(direction*scale,0,0,scale,x,0));
            dc.DrawGeometry(NoteFittingMetal,NoteFittingEdge,NoteFittingPlate);
            dc.DrawGeometry(null,NoteFittingEdge,NoteFittingBevel);
            dc.DrawEllipse(NoteFittingRivet,NoteFittingEdge,new Point(7.5,7.3),3.7,3.7);
            dc.Pop();
        }
        const double dividerY=23.5;
        dc.DrawLine(NoteJournalHairline,new Point(8,dividerY),new Point(center-6,dividerY));
        dc.DrawLine(NoteJournalHairline,new Point(center+6,dividerY),new Point(right,dividerY));
        Polygon(dc,NoteJournalBrass,new Point(center-3,dividerY),new Point(center,dividerY-2.5),
            new Point(center+3,dividerY),new Point(center,dividerY+2.5));
    }

    private static void DrawNoteCategoryAccent(DrawingContext dc, Rect band, double labelWidth)
    {
        var center=Center(band);
        double space=(band.Width-labelWidth)/2;
        if (space<18) return;
        double reach=Math.Min(36,space-4);
        double y=Math.Floor(center.Y)+.5;
        foreach (int side in new[] {-1,1})
        {
            double x=center.X+side*(labelWidth/2+9);
            double end=center.X+side*(labelWidth/2+reach);
            dc.DrawLine(NoteCategoryHairline,new Point(x+side*3,y),new Point(end,y));
            Polygon(dc,NoteJournalBrass,new Point(x-1.6,y),new Point(x,y-1.6),
                new Point(x+1.6,y),new Point(x,y+1.6));
        }
    }

    private void InitializeNotePane()
    {
        notePaneSlide.Transform=notePaneTranslation;
        notesVisual.Clip=notePaneShape;
        notePaneShape.Changed+=(_,_)=>NotePaneGeometryChanged?.Invoke();
        notePaneSlide.Children.Add(notesVisual);
        notePaneHost.Children.Add(notePaneSlide);
        AddVisualChild(notePaneHost);
    }

    private void ShowNotePane(double height)
    {
        double width=Math.Max(0,noteWidth-4);
        bool reopening=!notePaneOpen && notePaneTargetWidth>0;
        bool opening=!notePaneOpen;
        notePaneOpen=true;
        bool animate=IsLoaded && IsVisible && SystemParameters.ClientAreaAnimation;
        if (notePaneHost.Clip is not RectangleGeometry viewport || viewport.Rect!=new Rect(0,0,width+1,ActualHeight))
            notePaneHost.Clip=new RectangleGeometry(new Rect(0,0,width+1,ActualHeight));
        double previousHeight=notePaneShape.Rect.Height;
        if (width!=notePaneTargetWidth || height!=notePaneTargetHeight)
        {
            var target=new Rect(.5,.5,width-1,height);
            notePaneShape.Rect=target;
            if (!opening && animate && Math.Abs(previousHeight-height)>.75)
            {
                var motion=new RectAnimation(new Rect(.5,.5,width-1,previousHeight),target,TimeSpan.FromMilliseconds(285))
                {
                    EasingFunction=new CubicEase { EasingMode=EasingMode.EaseInOut },
                    FillBehavior=FillBehavior.Stop
                };
                motion.Completed+=(_,_)=>
                {
                    if (Map is { } map && notePaneOpen) RedrawNoteLines(map);
                    NotePaneGeometryChanged?.Invoke();
                };
                notePaneShape.BeginAnimation(RectangleGeometry.RectProperty,motion);
            }
            else notePaneShape.BeginAnimation(RectangleGeometry.RectProperty,null);
        }
        notePaneTargetHeight=height;
        notePaneTargetWidth=width;
        NotePaneGeometryChanged?.Invoke();
        if (!opening) return;
        double start=reopening ? notePaneTranslation.X : -width;
        AnimateNotePaneX(start,0,animate,false);
    }

    private void HideNotePane()
    {
        if (!notePaneOpen) return;
        notePaneOpen=false;
        AnimateNotePaneX(notePaneTranslation.X,-notePaneTargetWidth-1,
            IsLoaded && IsVisible && SystemParameters.ClientAreaAnimation,true);
    }

    private void AnimateNotePaneX(double from,double to,bool animate,bool closing)
    {
        long revision=++notePaneRevision;
        void Settle()
        {
            if (notePaneRevision!=revision) return;
            if (closing) ClearNotePane();
            else if (Map is { } map) RedrawNoteLines(map);
            NotePaneGeometryChanged?.Invoke();
        }
        notePaneTranslation.X=to;
        if (!animate || Math.Abs(from-to)<.5)
        {
            notePaneTranslation.BeginAnimation(TranslateTransform.XProperty,null);
            Settle();
            return;
        }
        var motion=new DoubleAnimation(from,to,TimeSpan.FromMilliseconds(closing ? 280 : 355))
        {
            EasingFunction=new SineEase { EasingMode=EasingMode.EaseInOut },
            FillBehavior=FillBehavior.Stop
        };
        motion.Completed+=(_,_)=>Settle();
        notePaneTranslation.BeginAnimation(TranslateTransform.XProperty,motion);
    }

    private void ClearNotePane()
    {
        ++notePaneRevision;
        notePaneOpen=false;
        notePaneTargetWidth=notePaneTargetHeight=0;
        notePaneShape.BeginAnimation(RectangleGeometry.RectProperty,null);
        notePaneShape.Rect=new Rect();
        notePaneTranslation.BeginAnimation(TranslateTransform.XProperty,null);
        notePaneTranslation.X=0;
        Erase(notesVisual);
    }
}
