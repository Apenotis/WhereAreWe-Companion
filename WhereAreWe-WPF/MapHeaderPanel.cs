#nullable enable
using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

/// <summary>Floats the title and map choices without reserving a strip above the canvas.</summary>
public sealed class MapHeaderPanel : Panel
{
    private const double MaxBanner=520, Edge=3, Gap=7, MinSharedBanner=136;
    public static readonly DependencyProperty MarkerRailWidthProperty =
        DependencyProperty.Register(nameof(MarkerRailWidth),typeof(double),typeof(MapHeaderPanel),
            new FrameworkPropertyMetadata(43d,FrameworkPropertyMetadataOptions.AffectsMeasure));
    public double MarkerRailWidth
    {
        get => (double)GetValue(MarkerRailWidthProperty);
        set => SetValue(MarkerRailWidthProperty,value);
    }
    private double leftInset, rightInset;

    internal void SetMapInsets(double left,double right)
    {
        if(leftInset==left && rightInset==right) return;
        leftInset=left;
        rightInset=right;
        InvalidateMeasure();
    }

    private (double Left,double Available) ControlsSpace(double width)
    {
        double left=Math.Clamp(leftInset+Edge,0,width);
        return (left,Math.Max(0,width-rightInset-MarkerRailWidth-left-Edge));
    }

    private (double Center,double BannerWidth,bool Shared) Plan(double width,double controlsWidth)
    {
        double left=Math.Clamp(leftInset,0,width);
        double right=Math.Clamp(width-rightInset,left,width);
        double center=(left+right)/2;
        double half=Math.Max(0,Math.Min(center-left-Edge,right-MarkerRailWidth-Edge-center));
        // Reserve only horizontal room at normal widths. On narrow windows
        // float the picker below the centered banner, not the banner below a toolbar.
        double sharedHalf=Math.Min(half,center-left-Edge-controlsWidth-Gap);
        bool shared=controlsWidth>0 && sharedHalf>=MinSharedBanner/2;
        return (center,Math.Min(MaxBanner,2*(shared ? sharedHalf : half)),shared);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if(InternalChildren.Count==0) return default;
        double width=double.IsPositiveInfinity(availableSize.Width)
            ? MaxBanner+leftInset+rightInset+2*(MarkerRailWidth+Edge)+400 : availableSize.Width;
        var banner=InternalChildren[0];
        UIElement? controls=InternalChildren.Count>1?InternalChildren[1]:null;
        controls?.Measure(new Size(ControlsSpace(width).Available,availableSize.Height));
        double controlsWidth=controls?.DesiredSize.Width??0;
        var plan=Plan(width,controlsWidth);
        banner.Measure(new Size(plan.BannerWidth,availableSize.Height));
        double bannerHeight=banner.DesiredSize.Height, controlsHeight=controls?.DesiredSize.Height??0;
        return new Size(width,plan.Shared?Math.Max(bannerHeight,controlsHeight):
            bannerHeight+controlsHeight+(bannerHeight>0 && controlsHeight>0?Gap:0));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if(InternalChildren.Count==0) return finalSize;
        var banner=InternalChildren[0];
        UIElement? controls=InternalChildren.Count>1?InternalChildren[1]:null;
        var space=ControlsSpace(finalSize.Width);
        double controlsWidth=Math.Min(controls?.DesiredSize.Width??0,space.Available);
        var plan=Plan(finalSize.Width,controlsWidth);
        double bannerHeight=banner.DesiredSize.Height, controlsHeight=controls?.DesiredSize.Height??0;
        banner.Arrange(new Rect(plan.Center-plan.BannerWidth/2,0,plan.BannerWidth,bannerHeight));
        double top=plan.Shared?Math.Max(0,(bannerHeight-controlsHeight)/2):bannerHeight+(bannerHeight>0 && controlsHeight>0?Gap:0);
        controls?.Arrange(new Rect(space.Left,top,controlsWidth,controlsHeight));
        return finalSize;
    }
}