#nullable enable
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    private bool UseDungeonSprites => settings.UseDungeonSprites;
    private Button? spriteGalleryButton;

    private void AddSpriteGalleryButton()
    {
        spriteGalleryButton = new Button
        {
            Width = 33, Height = 30, Margin = new Thickness(0,0,0,5), Padding = new Thickness(0),
            Content = SpriteImage(DungeonSprites.Object("door"), 17)
        };
        spriteGalleryButton.Click += (_, _) => OpenSpriteGallery();
        MarkerToolList.Children.Add(spriteGalleryButton);
        Overview.MarkerPreviewSprite = id => UseDungeonSprites ? DungeonSprites.Tool(id, settings.Theme) : null;
    }

    private FrameworkElement CreateMarkerToolContent(MarkerTool tool) =>
        UseDungeonSprites ? SpriteImage(DungeonSprites.Tool(tool.Id, settings.Theme), 23) : ClassicMarkerGlyph(tool);

    private static FrameworkElement ClassicMarkerGlyph(MarkerTool tool) => new TextBlock
        {
            Text = tool.Glyph, FontSize = 21, FontWeight = FontWeights.SemiBold,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
            Foreground = MarkerBrushes[tool.Id]
        };

    private void ApplyDungeonSpriteStyle()
    {
        Overview.SetDungeonSpriteStyle(UseDungeonSprites);
        foreach (var tool in MarkerTools)
            if (markerButtons.TryGetValue(tool.Id, out var button))
                button.Content = CreateMarkerToolContent(tool);
        if (spriteGalleryButton != null)
            spriteGalleryButton.Content = SpriteImage(DungeonSprites.Object("door", settings.Theme), 17);
    }

    private static Image SpriteImage(ImageSource source, double size) => new()
    {
        Source = source, Width = size, Height = size, Stretch = Stretch.Uniform,
        HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
        IsHitTestVisible = false
    };

    private void UpdateSpriteGalleryLabel()
    {
        if (spriteGalleryButton == null)
            return;
        var title = Ui("Symbolstile und Dungeon-Vorschau", "Icon styles and dungeon preview");
        spriteGalleryButton.ToolTip = title;
        AutomationProperties.SetName(spriteGalleryButton, title);
    }

    private void OpenSpriteGallery()
    {
        var title = Ui("Symbolwerkstatt", "Icon workshop");
        var gallery = new Window
        {
            Title = title, Owner = this, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner,
            Width = 666, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
            FontFamily = FontFamily, FontSize = FontSize, Background = new SolidColorBrush(Color.FromRgb(26,39,47)),
            Foreground = Brushes.WhiteSmoke
        };
        gallery.Resources[typeof(Button)] = Resources[typeof(Button)];
        var body = new StackPanel { Margin = new Thickness(21,17,21,17) };
        var header = new TextBlock
        {
            Text = Ui("Symbole je Kartenstil", "Icons by map style"), FontSize = 26, FontWeight = FontWeights.SemiBold,
            Foreground = new SolidColorBrush(Color.FromRgb(242,212,159))
        };
        body.Children.Add(header);
        body.Children.Add(GalleryCaption(Ui("Werkzeugtasche · klassisch und fünf Preset-Stile",
            "Tools · classic and five preset styles")));
        string PresetName(int preset) => preset switch
        {
            0 => Ui("Dunkel", "Dark"),
            1 => Ui("Pergament", "Parchment"),
            3 => Ui("Silbergravur", "Silver engraving"),
            5 => Ui("Kalkstein", "Limestone"),
            6 => Ui("Kalksteinhöhle", "Limestone cave"),
            _ => Ui("Klassisch", "Classic")
        };
        foreach (int preset in new[] { -1 }.Concat(DungeonSprites.Presets))
        {
            var row = new DockPanel();
            var label = new TextBlock
            {
                Text = PresetName(preset), Width = 155, VerticalAlignment = VerticalAlignment.Center,
                FontWeight = preset == settings.Theme ? FontWeights.Bold : FontWeights.Normal
            };
            DockPanel.SetDock(label, Dock.Left);
            row.Children.Add(label);
            var tools = new UniformGrid { Columns = 8, Rows = 1 };
            foreach (var tool in MarkerTools)
            {
                var art = preset < 0 ? ClassicMarkerGlyph(tool) : SpriteImage(DungeonSprites.Tool(tool.Id, preset), 23);
                var swatch = GallerySwatch(art, false);
                var name = Ui(tool.De, tool.En);
                AutomationProperties.SetName(swatch, name);
                swatch.ToolTip = name;
                tools.Children.Add(swatch);
            }
            row.Children.Add(tools);
            body.Children.Add(row);
        }

        body.Children.Add(GalleryCaption(Ui($"Dungeon-Objekte ({PresetName(settings.Theme)}) · heller und dunkler Grund",
            $"Dungeon objects ({PresetName(settings.Theme)}) · light and dark background")));
        var objects = new UniformGrid { Columns = 5, Rows = 1 };
        var names = new[] { Ui("Türknopf","Door button"), Ui("Tür*","Door*"), Ui("Schalter*","Switch*"), Ui("Fallgrube","Pit"), Ui("Hebel","Lever") };
        for (int i = 0; i < DungeonSprites.Objects.Length; i++)
        {
            var stack = new StackPanel();
            var pair = new UniformGrid { Columns = 2, Rows = 1 };
            pair.Children.Add(GallerySwatch(SpriteImage(DungeonSprites.Object(DungeonSprites.Objects[i], settings.Theme), 23), true));
            pair.Children.Add(GallerySwatch(SpriteImage(DungeonSprites.Object(DungeonSprites.Objects[i], settings.Theme), 23), false));
            stack.Children.Add(pair);
            stack.Children.Add(new TextBlock
            {
                Text = names[i], HorizontalAlignment = HorizontalAlignment.Center, Margin = new Thickness(0,3,0,0)
            });
            objects.Children.Add(stack);
        }
        body.Children.Add(objects);
        body.Children.Add(new TextBlock
        {
            Text = Ui("Türknopf, Fallgrube und Hebel erscheinen auch in Karte und Legende. *Nur Entwurf: Türen behalten Richtung und Zustand, Wandobjekte ihre bisherigen Zeichen.",
                "Door buttons, pits and levers also appear on the map and in the legend. *Concept only: doors retain direction and state, wall objects keep their existing glyphs."),
            Foreground = new SolidColorBrush(Color.FromRgb(187,203,212)), TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(0,11,0,13)
        });

        var footer = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
        var choose = new Button
        {
            Content = UseDungeonSprites ? Ui("Klassische Werkzeuge verwenden", "Use classic tools") :
                Ui("Preset-Symbole verwenden", "Use preset icons"),
            Margin = new Thickness(0,0,7,0), Padding = new Thickness(9,4,9,4), IsDefault = true
        };
        choose.Click += (_, _) =>
        {
            settings.UseDungeonSprites = !UseDungeonSprites;
            if (!TryPersist())
            {
                settings.UseDungeonSprites = !UseDungeonSprites;
                choose.Content = Ui("Symbolstil konnte nicht gespeichert werden", "Could not save icon style");
                return;
            }
            ApplyDungeonSpriteStyle();
            ActivateMarkerTool(null);
            displayedLegend = null;
            RefreshLegend();
            gallery.Close();
        };
        var close = new Button { Content = Ui("Schließen", "Close"), IsCancel = true, Padding = new Thickness(9,4,9,4) };
        footer.Children.Add(choose);
        footer.Children.Add(close);
        body.Children.Add(footer);
        gallery.MaxHeight = SystemParameters.WorkArea.Height;
        gallery.Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        gallery.ShowDialog();
    }

    private static TextBlock GalleryCaption(string text) => new()
    {
        Text = text, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0,13,0,5)
    };

    private static Border GallerySwatch(UIElement child, bool light) => new()
    {
        Child = child, Height = 31, Margin = new Thickness(2,2,2,2), CornerRadius = new CornerRadius(4),
        Background = new SolidColorBrush(light ? Color.FromRgb(208,192,154) : Color.FromRgb(41,58,68)),
        BorderBrush = new SolidColorBrush(Color.FromRgb(80,103,114)), BorderThickness = new Thickness(1)
    };
}
