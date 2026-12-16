#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;


namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private Action? clearWorkshopPreview;
    private Border? workshopDrawer;
    private bool workshopClosing;
    private EventHandler? workshopFrame;
    private IInputElement? priorWorkshopFocus;

    private void PresentWorkshopDrawer(FrameworkElement content,Action clearPreview)
    {
        priorWorkshopFocus=Keyboard.FocusedElement;
        workshopClosing=false;
        var translate=new TranslateTransform();

        var layout=new DockPanel { LastChildFill=true };
        var heading=new DockPanel { Background=new SolidColorBrush(Color.FromRgb(39,55,64)),
            Margin=new Thickness(0,0,0,1) };
        var close=new Button { Content="×", FontSize=20, Padding=new Thickness(10,0,10,2),
            Margin=new Thickness(0,6,9,6), VerticalAlignment=VerticalAlignment.Center };
        AutomationProperties.SetName(close,Ui("Werkzeugkasten schließen","Close toolbox"));
        close.Click += (_,_) => DismissWorkshopDrawer();
        DockPanel.SetDock(close,Dock.Right);
        heading.Children.Add(close);
        var titles = new StackPanel { Margin = new Thickness(17, 7, 10, 7), VerticalAlignment = VerticalAlignment.Center };
        titles.Children.Add(new TextBlock { Text=Ui("Werkzeugkasten","Toolbox"),
            FontSize=20, FontWeight=FontWeights.SemiBold, Foreground=new SolidColorBrush(Color.FromRgb(239,216,169)),
            TextWrapping=TextWrapping.Wrap });
        titles.Children.Add(new TextBlock
        {
            Text=Ui("Ein Thema für Karte und Werkzeuge", "One theme for map and tools"),
            FontSize=12, Foreground=Brushes.LightSteelBlue, TextWrapping=TextWrapping.Wrap
        });
        heading.Children.Add(titles);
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
                : new Point(WorkshopHost.ActualWidth-MarkerToolsRail.Width,48);
            double right=Math.Clamp(WorkshopHost.ActualWidth-origin.X+6,20,84);
            double top=Math.Clamp(origin.Y,36,Math.Max(36,WorkshopHost.ActualHeight*.18));
            track.Margin=new Thickness(12,top,right,20);
            // The test corridor provides context; use more of the window for readable choices.
            // Keep a strip of the map and the right-hand toolbox accessible.
            double width=WorkshopHost.ActualWidth;
            double share=width>=1450 ? .84 : .80;
            track.Width=panel.Width=Math.Max(1,Math.Min(1680,Math.Min(width*share,width-right-12)));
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
        PreviewKeyDown += escape;
        clearWorkshopPreview=() =>
        {
            WorkshopHost.SizeChanged -= fit;
            PreviewKeyDown -= escape;
            clearPreview();
        };
        workshopDrawer=panel;

        WorkshopHost.Children.Add(track);
        bool animate=DrawerAnimationsEnabled;

        WorkshopHost.Visibility=Visibility.Visible;
        Fit();
        panel.Unloaded+=(_,_) => { if(workshopDrawer==panel) StopWorkshopMotion(); };
        if (!animate) { close.Focus(); return; }

        panel.CacheMode=new BitmapCache();
        panel.IsHitTestVisible=false;
        translate.X=panel.Width;
        AnimateWorkshop(panel,1,0,() =>
        {
            panel.CacheMode=null;
            panel.IsHitTestVisible=true;
            close.Focus();
        });
    }

    private void DismissWorkshopDrawer()
    {
        if (workshopClosing || workshopDrawer is not { } panel) return;
        workshopClosing=true;
        panel.IsHitTestVisible=false;
        var shift=(TranslateTransform)panel.RenderTransform;
        double position=Math.Clamp(shift.X/Math.Max(panel.Width,1),0,1);
        if (!DrawerAnimationsEnabled || position>=.999)
        {
            FinishWorkshopClose();
            return;
        }
        panel.CacheMode ??= new BitmapCache();
        AnimateWorkshop(panel,position,1,FinishWorkshopClose);
    }

    private void AnimateWorkshop(Border panel,double from,double to,Action complete)
    {
        StopWorkshopMotion();
        var shift=(TranslateTransform)panel.RenderTransform;
        TimeSpan? previousFrame=null;
        double elapsed=0;
        double duration=Math.Max(120,DrawerMotion.WorkshopMilliseconds*Math.Abs(to-from));
        workshopFrame=(_,e) =>
        {
            if (workshopDrawer!=panel) { StopWorkshopMotion(); return; }
            if (e is not RenderingEventArgs frame) return;
            if (previousFrame is { } previous)
                elapsed=DrawerMotion.WorkshopFrame(elapsed,(frame.RenderingTime-previous).TotalMilliseconds,duration);
            previousFrame=frame.RenderingTime;
            double fraction=DrawerMotion.WorkshopPosition(elapsed/duration);
            shift.X=panel.Width*(from+(to-from)*fraction);
            if(elapsed<duration) return;
            StopWorkshopMotion();
            complete();
        };
        CompositionTarget.Rendering+=workshopFrame;
    }

    private void StopWorkshopMotion()
    {
        if(workshopFrame==null) return;
        CompositionTarget.Rendering-=workshopFrame;
        workshopFrame=null;
    }

    private void FinishWorkshopClose()
    {
        StopWorkshopMotion();
        WorkshopHost.Visibility=Visibility.Collapsed;
        WorkshopHost.Children.Clear();
        workshopDrawer=null;
        var cleanup=clearWorkshopPreview;
        clearWorkshopPreview=null;
        cleanup?.Invoke();
        if (priorWorkshopFocus is { } focus) Keyboard.Focus(focus);
        priorWorkshopFocus=null;
    }

}
