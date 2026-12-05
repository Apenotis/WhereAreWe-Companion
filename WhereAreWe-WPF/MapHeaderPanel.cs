using System.Windows;
using System.Windows.Controls;

namespace WhereAreWe.Wpf;

/// <summary>Shares a row when the title fits centered over the map, otherwise stacks.</summary>
public sealed class MapHeaderPanel : Panel
{
    private const double MaxBanner = 520, MinInlineBanner = 160, Gap = 8, Edge = 6;
    private double leftInset, rightInset, naturalButtonsWidth;

    internal void SetMapInsets(double left, double right)
    {
        if (leftInset == left && rightInset == right) return;
        leftInset = left;
        rightInset = right;
        InvalidateMeasure();
    }

    private (double Center, double BannerWidth, bool Inline) Plan(double width, double buttonsWidth)
    {
        // Insets represent the notes and marker rail outside the map itself.
        double left = Math.Clamp(leftInset + Edge, 0, width);
        double right = Math.Clamp(width - rightInset - Edge, left, width);
        double center = (left + right) / 2;
        double maxBanner = Math.Min(MaxBanner, right - left);
        double inlineWidth = Math.Min(maxBanner, 2 * (center - buttonsWidth - Gap));
        return inlineWidth >= MinInlineBanner
            ? (center, inlineWidth, true)
            : (center, maxBanner, false);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var buttons = InternalChildren[0];
        var banner = InternalChildren[1];
        buttons.Measure(new Size(double.PositiveInfinity,double.PositiveInfinity));
        naturalButtonsWidth = buttons.DesiredSize.Width;
        double width = double.IsPositiveInfinity(availableSize.Width)
            ? MaxBanner + leftInset + rightInset + 2 * (naturalButtonsWidth + Gap)
            : availableSize.Width;
        var layout = Plan(width,naturalButtonsWidth);
        bool showTitle = banner.Visibility != Visibility.Collapsed;
        buttons.Measure(new Size(showTitle && layout.Inline ? naturalButtonsWidth : width,double.PositiveInfinity));
        banner.Measure(new Size(layout.BannerWidth,double.PositiveInfinity));
        double height = showTitle && layout.Inline
            ? Math.Max(buttons.DesiredSize.Height,banner.DesiredSize.Height)
            : buttons.DesiredSize.Height + banner.DesiredSize.Height;
        return new Size(width,height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var buttons = InternalChildren[0];
        var banner = InternalChildren[1];
        var layout = Plan(finalSize.Width,naturalButtonsWidth);
        double buttonsHeight = buttons.DesiredSize.Height;
        double bannerHeight = banner.DesiredSize.Height;
        bool inline = layout.Inline && banner.Visibility != Visibility.Collapsed;
        buttons.Arrange(new Rect(0,inline ? (finalSize.Height-buttonsHeight)/2 : 0,
            inline ? buttons.DesiredSize.Width : finalSize.Width,buttonsHeight));
        banner.Arrange(new Rect(layout.Center-layout.BannerWidth/2,
            inline ? (finalSize.Height-bannerHeight)/2 : buttonsHeight,layout.BannerWidth,bannerHeight));
        return finalSize;
    }
}
