#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private Action? clearWorkshopPreview;
    private Border? workshopDrawer, workshopShade;
    private bool workshopClosing;
    private IInputElement? priorWorkshopFocus;

    private void PresentWorkshopDrawer(FrameworkElement content,Action clearPreview)
    {
        priorWorkshopFocus=Keyboard.FocusedElement;
        workshopClosing=false;
        var translate=new TranslateTransform();
        var shade=new Border { Background=new SolidColorBrush(Color.FromArgb(96,7,13,16)) };
        shade.MouseLeftButtonDown += (_,e) => { e.Handled=true; DismissWorkshopDrawer(); };
        var layout=new DockPanel { LastChildFill=true };
        var heading=new DockPanel { Background=new SolidColorBrush(Color.FromRgb(39,55,64)),
            Margin=new Thickness(0,0,0,1) };
        var close=new Button { Content="×", FontSize=20, Padding=new Thickness(10,0,10,2),
            Margin=new Thickness(0,6,9,6), VerticalAlignment=VerticalAlignment.Center };
        AutomationProperties.SetName(close,Ui("Symbolwerkstatt schließen","Close icon workshop"));
        close.Click += (_,_) => DismissWorkshopDrawer();
        DockPanel.SetDock(close,Dock.Right);
        heading.Children.Add(close);
        heading.Children.Add(new TextBlock { Text=Ui("Symbolwerkstatt","Icon workshop"),
            Margin=new Thickness(17,0,10,0), VerticalAlignment=VerticalAlignment.Center,
            FontSize=16, FontWeight=FontWeights.SemiBold, Foreground=new SolidColorBrush(Color.FromRgb(239,216,169)) });
        DockPanel.SetDock(heading,Dock.Top);
        layout.Children.Add(heading);
        layout.Children.Add(content);
        var panel=new Border { Background=new SolidColorBrush(Color.FromRgb(26,39,47)),
            BorderBrush=new SolidColorBrush(Color.FromRgb(119,109,91)), BorderThickness=new Thickness(1),
            CornerRadius=new CornerRadius(8), HorizontalAlignment=HorizontalAlignment.Right,
            VerticalAlignment=VerticalAlignment.Top, RenderTransform=translate, Child=layout };
        var track=new Grid { ClipToBounds=true, HorizontalAlignment=HorizontalAlignment.Right,
            VerticalAlignment=VerticalAlignment.Top };
        track.Children.Add(panel);
        AutomationProperties.SetAutomationId(panel,"WorkshopDrawer");
        KeyboardNavigation.SetTabNavigation(panel,KeyboardNavigationMode.Cycle);
        void Fit()
        {
            // Reveal from just beside the toolbox button, not from the screen edge.
            var origin=spriteGalleryButton is { IsVisible:true } launcher
                ? launcher.TranslatePoint(new Point(),WorkshopHost)
                : new Point(WorkshopHost.ActualWidth-43,48);
            double right=Math.Clamp(WorkshopHost.ActualWidth-origin.X+6,20,84);
            double top=Math.Clamp(origin.Y,36,Math.Max(36,WorkshopHost.ActualHeight*.18));
            track.Margin=new Thickness(12,top,right,20);
            track.Width=panel.Width=Math.Clamp(WorkshopHost.ActualWidth-right-26,1,1332);
            panel.MaxHeight=Math.Max(1,WorkshopHost.ActualHeight-top-20);
        }
        // The host may not have a layout yet when shown for the first time.
        SizeChangedEventHandler fit=(_,_)=>Fit();
        WorkshopHost.SizeChanged += fit;
        KeyEventHandler escape=(_,e) => {
            if(e.Key!=Key.Escape) return;
            e.Handled=true;
            DismissWorkshopDrawer();
        };
        WorkshopHost.KeyDown += escape;
        clearWorkshopPreview=() =>
        {
            WorkshopHost.SizeChanged -= fit;
            WorkshopHost.KeyDown -= escape;
            clearPreview();
        };
        workshopDrawer=panel;
        workshopShade=shade;
        WorkshopHost.Children.Add(shade);
        WorkshopHost.Children.Add(track);
        bool animate=DrawerAnimationsEnabled;
        if(animate)
        {
            shade.Opacity=0;
        }
        WorkshopHost.Visibility=Visibility.Visible;
        Fit();
        MapperSurface.IsEnabled=false;
        close.Focus();
        if(animate)
        {
            translate.X=panel.Width;
            // Arrange the panel before the first frame; construction and icon
            // measurement should not consume time from the transition itself.
            EventHandler? start=null;
            start=(_,_) =>
            {
                CompositionTarget.Rendering -= start;
                if(workshopClosing || workshopDrawer!=panel) return;
                translate.X=panel.Width;
                var slide=WorkshopSlide(panel.Width,0,660,opening:true);
                translate.BeginAnimation(TranslateTransform.XProperty,slide);
                shade.BeginAnimation(OpacityProperty,WorkshopMotion(0,1,385));
            };
            CompositionTarget.Rendering += start;
        }
    }

    private void DismissWorkshopDrawer()
    {
        if (workshopClosing || workshopDrawer is not { } panel || workshopShade is not { } shade) return;
        workshopClosing=true;
        panel.IsHitTestVisible=false;
        if (!DrawerAnimationsEnabled) { FinishWorkshopClose(); return; }
        var shift=(TranslateTransform)panel.RenderTransform;
        var slide=WorkshopSlide(shift.X,panel.Width,480,opening:false);
        slide.Completed += (_,_) => FinishWorkshopClose();
        shift.BeginAnimation(TranslateTransform.XProperty,slide);
        shade.BeginAnimation(OpacityProperty,WorkshopMotion(shade.Opacity,0,480));
    }

    private void FinishWorkshopClose()
    {
        WorkshopHost.Visibility=Visibility.Collapsed;
        WorkshopHost.Children.Clear();
        workshopDrawer=workshopShade=null;
        MapperSurface.IsEnabled=true;
        var cleanup=clearWorkshopPreview;
        clearWorkshopPreview=null;
        cleanup?.Invoke();
        if (priorWorkshopFocus is { } focus) Keyboard.Focus(focus);
        priorWorkshopFocus=null;
    }

    private static DoubleAnimation WorkshopMotion(double from,double to,int milliseconds) =>
        new(from,to,TimeSpan.FromMilliseconds(milliseconds))
        {
            EasingFunction=new SineEase { EasingMode=EasingMode.EaseInOut },
            FillBehavior=FillBehavior.HoldEnd
        };

    private static DoubleAnimationUsingKeyFrames WorkshopSlide(double from,double to,int milliseconds,bool opening) =>
        new()
        {
            FillBehavior=FillBehavior.HoldEnd,
            KeyFrames=[
                new LinearDoubleKeyFrame(from,KeyTime.FromTimeSpan(TimeSpan.Zero)),
                new SplineDoubleKeyFrame(to,KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(milliseconds)),
                    opening ? new KeySpline(.34,0,.23,1) : new KeySpline(.34,0,.52,1))
            ]
        };
}
