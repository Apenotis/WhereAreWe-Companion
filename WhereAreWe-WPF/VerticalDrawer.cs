using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Animation;

namespace WhereAreWe.Wpf;

internal static class DrawerMotion
{
    internal const int Milliseconds = 360;
    internal static bool Enabled => SystemParameters.ClientAreaAnimation;

    // A cold WPF layout or expensive frame must not advance the workshop
    // straight to its destination. Step only as far as a normal frame could.
    internal const double WorkshopMilliseconds = 420;
    internal static double WorkshopFrame(double elapsed,double frameDelta,double duration) =>
        Math.Min(duration,elapsed+Math.Clamp(frameDelta,0,1000d/30));
    internal static double WorkshopPosition(double progress) =>
        (1-Math.Cos(Math.PI*Math.Clamp(progress,0,1)))/2;

    internal static DoubleAnimation Slide(double from, double to, double fullDistance) =>
        new(from, to, TimeSpan.FromMilliseconds(Math.Clamp(
            Math.Abs(to - from) / Math.Max(.01, fullDistance) * Milliseconds, 110, Milliseconds)))
        {
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
            FillBehavior = FillBehavior.HoldEnd
        };
}

// Measures the full child at a stable width: the clip reveals it without
// compressing or re-wrapping buttons at each animation frame.
public sealed class VerticalDrawer : Decorator
{
    private static readonly DependencyProperty RevealProperty = DependencyProperty.Register(
        "Reveal", typeof(double), typeof(VerticalDrawer),
        new FrameworkPropertyMetadata(0d, FrameworkPropertyMetadataOptions.AffectsMeasure));

    private long revision;
    private double Reveal
    {
        get => (double)GetValue(RevealProperty);
        set => SetValue(RevealProperty, value);
    }

    public VerticalDrawer()
    {
        ClipToBounds = true;
        Visibility = Visibility.Collapsed;
        IsHitTestVisible = false;
    }

    internal bool Expanded { get; private set; }

    internal void SetExpanded(bool expanded, bool animate = true)
    {
        if (animate && Expanded == expanded) return;
        Expanded = expanded;
        long change = ++revision;
        double start = Reveal, end = expanded ? 1 : 0;
        IsHitTestVisible = expanded;
        void Settle()
        {
            if (change != revision) return;
            BeginAnimation(RevealProperty, null);
            Reveal = end;
            Visibility = expanded ? Visibility.Visible : Visibility.Collapsed;
        }

        if (!animate || !IsLoaded || !DrawerMotion.Enabled || Math.Abs(start - end) < .01)
        {
            Settle();
            return;
        }

        Visibility = Visibility.Visible;
        var motion = DrawerMotion.Slide(start, end, 1);
        motion.Completed += (_, _) => Settle();
        BeginAnimation(RevealProperty, motion);
    }

    protected override Size MeasureOverride(Size constraint)
    {
        if (Child == null) return new Size();
        Child.Measure(new Size(constraint.Width, double.PositiveInfinity));
        return new Size(Child.DesiredSize.Width, Child.DesiredSize.Height * Reveal);
    }

    protected override Size ArrangeOverride(Size size)
    {
        if (Child != null)
        {
            double fullHeight = Child.DesiredSize.Height;
            Child.Arrange(new Rect(0, size.Height - fullHeight, size.Width, fullHeight));
        }
        return size;
    }
}
