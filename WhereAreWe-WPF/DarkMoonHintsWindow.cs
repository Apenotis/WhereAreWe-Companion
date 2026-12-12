#nullable enable
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using WhereAreWe.EyeOfTheBeholder;

namespace WhereAreWe.Wpf;

internal sealed class DarkMoonHintsWindow : CompanionHelpWindow
{
    private sealed record Step(string German, string English);

    // Independent wording based on the original SSI clue book; see the acceptance notes for chapter pages.
    // These are area hints, not verified quest flags or geometry.
    private static readonly IReadOnlyDictionary<int, Step[]> ByLevel = new Dictionary<int, Step[]>
    {
        [1] =
        [
            new("Wenn eine Tür hinter dir wieder zufällt, lohnt sich ein Blick auf den Boden.", "If a door shuts again behind you, look down at the floor."),
            new("Eine Druckplatte öffnet die Tür, solange etwas auf ihr liegt.", "A pressure plate keeps the door open only while something weighs it down."),
            new("Leg einen entbehrlichen Gegenstand auf die Platte. Dann kannst du durch die Tür östlich der Platte gehen.", "Leave a spare item on the plate and go through the door east of it.")
        ],
        [2] =
        [
            new("Ein Hebel kann mehr auslösen als nur eine Falle.", "A lever can do more than set off a trap."),
            new("Beim Hebel an der Westwand solltest du nach dem Ziehen sofort zurücktreten.", "At the lever on the west wall, step back as soon as you pull it."),
            new("Warte, bis der Feuerball eingeschlagen ist. Prüfe danach die Nische: Dort erscheint ein Schädelschlüssel.", "Wait for the fireball to hit the wall, then check the niche for a skull key.")
        ],
        [4] =
        [
            new("Du musst den Wald nicht allein nach dem Eingang absuchen.", "You don't have to search the forest for the entrance on your own."),
            new("Halte nach einer älteren Frau Ausschau und sprich sie auf den Tempel an.", "Look for an older woman and ask her about the temple."),
            new("Wenn sie anbietet, dich zum Eingang zu führen, nimm ihr Angebot an.", "If she offers to lead you to the entrance, accept her offer.")
        ],
        [5] =
        [
            new("Der Empfang am Eingang täuscht. Die Priester lassen dich nicht einfach in alle Räume.", "The welcome at the entrance is misleading. The priests won't let you roam freely."),
            new("Die Tür westlich vom Empfang ist bewacht. Wenn du hindurchwillst, kann das einen Kampf auslösen.", "The door west of the reception is guarded. Trying to pass can trigger a fight."),
            new("Um hier weiterzukommen, musst du die Priester am Eingang besiegen. Rechne damit, dass sie den Rückweg nach Osten schließen.", "To progress here, you must defeat the priests near the entrance. Be prepared for them to shut the way back east.")
        ],
        [6] =
        [
            new("In den Quartieren lohnt es sich, auch Möbel zu untersuchen.", "In the quarters, furniture can be worth a closer look."),
            new("Such in den Schlafräumen, wenn dir ein Schlüssel für die Kupferschlösser fehlt.", "If you need a key for the copper locks, check the sleeping quarters."),
            new("Klicke das Bett im Schlafraum an: Darin steckt ein Kupferschlüssel.", "Search the bed in the sleeping quarters to find a copper key.")
        ],
        [7] =
        [
            new("Die Lichtfelder sind eine Prüfung des Timings, nicht des Tempos.", "The light pads test your timing, not your speed."),
            new("Warte, bis das nächste blinkende Feld erlischt. Geh erst dann einen Schritt weiter.", "Wait for the next blinking pad to go dark before stepping onto it."),
            new("Folge den erlöschenden Feldern bis zum Auslöser. Er öffnet die beiden östlichen Durchgänge am Ende der Prüfung.",
                "Follow the blinking pads while they are dark until you reach the trigger. It opens both eastern passages at the end of the trial.")
        ],
        [3] =
        [
            new("Wenn deine Gruppe im Gang plötzlich andersherum steht, liegt es nicht an der Karte.", "If the party suddenly faces a different way in the corridor, the map isn't the problem."),
            new("Der Drehgang lässt sich abschalten. Such den Schalter vor dem Gang.", "The spinning corridor can be disabled. Look for its control before entering."),
            new("Drücke den Knopf an der Nordwand vor dem westlichen Drehgang.", "Press the button on the north wall before entering the western spinning corridor.")
        ],
        [8] =
        [
            new("Achte darauf, was der sprechende Mund am Ende seiner Ansage tut.", "Watch what the magic mouth does when its speech ends."),
            new("Bleib nach der Ansage nicht in seiner Schusslinie stehen.", "Don't stay directly in front of it once it finishes speaking."),
            new("Weiche nach Osten oder Westen aus, bevor der Feuerball losfliegt.", "Step east or west before the fireball comes out.")
        ],
        [9] =
        [
            new("Bei den Teleportern gibt es keine feste Reihenfolge zu entschlüsseln.", "There is no fixed teleporter sequence to decode."),
            new("Untersuche nach jedem Sprung das Ende des Gangs. Die Wandregale sehen wie Hände aus.", "After each jump, check the end of the corridor for hand-shaped shelves."),
            new("Sammle vier Darkmoon-Schlüssel aus den Händen und benutze sie an den vier Schlössern für die Osttür.", "Collect four Darkmoon keys from the hands and use them on the four locks controlling the east door.")
        ],
        [10] =
        [
            new("Wenn der Schalter verschwindet, sobald du losläufst, muss etwas zurückbleiben.", "If the button vanishes when you leave, something needs to stay behind."),
            new("Lege einen Gegenstand auf die Druckplatte, bevor du zum Schalter gehst.", "Place an item on the pressure plate before heading to the button."),
            new("Lass den Gegenstand liegen und drücke sofort den Knopf an der Südwand. So aktivierst du den Teleporter.", "Leave the item in place and go straight to the south-wall button to activate the teleporter.")
        ],
        [11] =
        [
            new("Eine Wandvertiefung braucht nicht immer einen gewöhnlichen Schlüssel.", "A recess in the wall doesn't always take an ordinary key."),
            new("Für diese Vertiefung brauchst du das Auge von Talon.", "This recess takes the Eye of Talon."),
            new("Setz das Auge von Talon kurz ein und nimm es wieder heraus. Die Tür geht auf, und das Auge brauchst du später noch.", "Insert the Eye of Talon and take it back out. The door opens, and you'll need the Eye again later.")
        ],
        [12] =
        [
            new("Die durchsichtige Wand vor der Treppe hat zwei getrennte Sicherungen.", "The transparent wall by the stairs has two separate locks."),
            new("Du brauchst hier zwei verschiedene Schlüssel, nicht zwei Exemplare desselben.", "You need two different keys here, not two copies of the same one."),
            new("Benutze den Muschelschlüssel und den Kristallschlüssel an ihren jeweiligen Schlössern. Dann wird die Treppe frei.", "Use the shell key and crystal key in their matching locks to clear the way to the stairs.")
        ],
        [13] =
        [
            new("Nicht jede Wandschnitzerei im Labyrinth ist bloß Schmuck.", "Not every wall carving in the maze is decorative."),
            new("Die sechs polierten Chromschilde passen in die Schnitzereien.", "The six polished chrome shields fit the carvings."),
            new("Hänge je einen Schild in jede der sechs Schnitzereien. Nimm sie nach dem Öffnen der Nordtür wieder mit.", "Hang one shield in each of the six carvings. Take them back once the north door opens.")
        ],
        [14] =
        [
            new("Das Portal ist ein Ausweg aus dem Gefängnis; zu welchem Ort es führt, hängt vom Schlüssel ab.", "The prison portal is a way out, and its destination depends on the key."),
            new("Der Steindolch und der Steinedelstein führen an verschiedene Orte.", "The stone dagger and the stone gem lead to different places."),
            new("Der Steindolch führt in die Tempelquartiere, der Steinedelstein in die Katakomben III.", "Use the stone dagger to reach the temple quarters, or the stone gem to reach Catacombs III.")
        ],
        [15] =
        [
            new("Wenn du wieder am selben Ort landest, muss das kein Irrweg sein.", "If you keep ending up in the same place, the route may not be the problem."),
            new("An den Wänden sitzen Hebel, die unsichtbare Teleporter steuern.", "Some wall levers control invisible teleporters."),
            new("Stell den Hebel am betroffenen Gang nach unten. Damit bleibt der zugehörige Teleporter aus.", "Put the lever in that corridor in the down position to turn its teleporter off.")
        ],
        [16] =
        [
            new("Wenn die Tür bei den dreieckigen Nischen nicht nachgibt, probier Magie statt eines Schlüssels.", "If the door by the triangular niches won't budge, try magic rather than a key."),
            new("Die beiden Nischen sind getrennte Ziele. Eine allein reicht nicht.", "The two niches are separate targets. One alone is not enough."),
            new("Wirke Magie bannen auf jede der beiden Nischen an der Ostwand. Dann öffnet sich die Tür im Osten.", "Cast Dispel Magic on each of the two niches on the east wall to open the eastern door.")
        ]
    };

    // Observed in the original game with the active mapper (EOB-II-Live-Prueflauf.md).
    // The pit can open again on a pressure plate, so a clear tile is not a solved flag.
    private static readonly Step[] CatacombPit =
    [
        new("Diese Unterbrechung im Gang ist nicht dauerhaft.", "This break in the passage is not permanent."),
        new("Such in der Nähe nach einem Hebel; er verändert den Boden im Gang.",
            "Look for a lever nearby; it changes the floor in the passage."),
        new("Betätige den Hebel an der Ostwand. Die Grube schließt sich. Die Druckplatte hinter der Grube öffnet sie wieder.",
            "Pull the lever on the east wall to close the pit. The pressure plate beyond it opens it again.")
    ];
    private static readonly MapAnchor CatacombPitAnchor = new(526, "Hebel auf Karte zeigen", "Show lever on map");

    private readonly bool english;
    private readonly TextBlock heading;
    private readonly ComboBox topic;
    private readonly StackPanel steps;
    private readonly Button reveal;
    private readonly Button mapButton;
    private readonly Func<int, int, bool>? canMarkTile;
    private readonly Action<int, int>? markTile;
    private readonly Action? clearMarker;

    // Verified anchors in the original DE/EN level scripts.
    // The forest anchor marks the route, not a purported location of the travelling NPC.
    private sealed record MapAnchor(int Tile, string German, string English);
    private static readonly IReadOnlyDictionary<int, MapAnchor> MapAnchors = new Dictionary<int, MapAnchor>
    {
        [DarkMoonPublicExits.Forest] = new(DarkMoonPublicExits.TempleEntrance, "Tempeleingang auf Karte zeigen", "Show temple entrance on map"),
        [DarkMoonPublicExits.Temple] = new(DarkMoonPublicExits.ForestExit, "Ausgang zum Wald auf Karte zeigen", "Show exit to the forest on map"),
        // LEVEL6.INF block 211 invokes the bed script that creates item 18 (Copper Key).
        // Original ScummVM play: west-wall lever at 355, niche one tile north at 323.
        [2] = new(355, "Hebel auf Karte zeigen", "Show lever on map"),
        [6] = new(211, "Bett auf Karte zeigen", "Show bed on map"),
        // Both editions land on 462, immediately north of the portal's script tile 494.
        [14] = new(462, "Zugang zum Gefängnisportal zeigen", "Show approach to the prison portal")
    };

    private int level = -1;
    private int nextStep;

    internal static bool Supports(int level) => ByLevel.ContainsKey(level);

    internal DarkMoonHintsWindow(bool english, int activeLevel, Func<int, int, bool>? canMarkTile = null,
        Action<int, int>? markTile = null, Action? clearMarker = null)
    {
        this.english = english;
        this.canMarkTile = canMarkTile;
        this.markTile = markTile;
        this.clearMarker = clearMarker;
        Closed += (_, _) => clearMarker?.Invoke();
        Title = L("Darkmoon: Gebietshinweise", "Darkmoon: Area hints");
        Width = Math.Min(490, SystemParameters.WorkArea.Width);
        SizeToContent = SizeToContent.Height;
        MaxHeight = SystemParameters.WorkArea.Height * .85;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        ShowInTaskbar = false;
        FontSize = 14;

        var layout = new DockPanel { Margin = new Thickness(14) };
        heading = new TextBlock { FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 8), TextWrapping = TextWrapping.Wrap };
        var header = new StackPanel();
        header.Children.Add(heading);
        topic = new ComboBox { Margin = new Thickness(0, 0, 0, 8), Name = "DarkMoonHintTopic", Visibility = Visibility.Collapsed };
        topic.Items.Add(L("Eine Tür fällt zu", "A door closes behind you"));
        topic.Items.Add(L("Ein unterbrochener Gang", "A break in the passage"));
        System.Windows.Automation.AutomationProperties.SetName(topic, L("Hinweisthema", "Hint topic"));
        header.Children.Add(topic);
        DockPanel.SetDock(header, Dock.Top);
        layout.Children.Add(header);
        var buttons = new WrapPanel { Margin = new Thickness(0, 10, 0, 0) };
        reveal = new Button { Content = L("Ersten Hinweis zeigen", "Show first hint"), Padding = new Thickness(10, 5, 10, 5) };
        var close = new Button { Content = L("Schließen", "Close"), IsCancel = true, Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(8, 0, 0, 0) };
        reveal.Click += (_, _) => RevealNext();
        close.Click += (_, _) => Close();
        buttons.Children.Add(reveal);
        buttons.Children.Add(close);
        mapButton = new Button { Padding = new Thickness(10, 5, 10, 5), Margin = new Thickness(0, 6, 8, 0) };
        mapButton.Click += (_, _) =>
        {
            if (GetMarkableAnchor() is { } anchor) this.markTile?.Invoke(level, anchor.Tile);
        };
        buttons.Children.Add(mapButton);
        DockPanel.SetDock(buttons, Dock.Bottom);
        layout.Children.Add(buttons);
        steps = new StackPanel();
        layout.Children.Add(new ScrollViewer { Content = steps, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Content = layout;
        topic.SelectionChanged += (_, _) => ResetTopic();
        SetLevel(activeLevel);
    }

    private string L(string de, string en) => english ? en : de;

    internal void SetLevel(int activeLevel)
    {
        if (level == activeLevel) return;
        level = activeLevel;
        heading.Text = DarkMoonAreaNames.ForLevel(level, english) ?? L("Aktuelles Gebiet", "Current area");
        topic.Visibility = level == 1 ? Visibility.Visible : Visibility.Collapsed;
        topic.SelectedIndex = level == 1 ? 0 : -1;
        ResetTopic();
    }

    private bool IsCatacombPit => level == 1 && topic.SelectedIndex == 1;
    private Step[]? CurrentSteps => IsCatacombPit ? CatacombPit : ByLevel.GetValueOrDefault(level);

    private void ResetTopic()
    {
        clearMarker?.Invoke();
        nextStep = 0;
        steps.Children.Clear();
        reveal.Content = L("Ersten Hinweis zeigen", "Show first hint");
        reveal.IsEnabled = Supports(level);
        RefreshMapButton();
        if (!reveal.IsEnabled)
            AppendHintText(L("Für dieses Gebiet gibt es noch keine gestuften Hinweise.", "There are no step-by-step hints for this area yet."));
    }

    private MapAnchor? GetMarkableAnchor()
    {
        if (markTile == null || CurrentSteps is not { } hints || nextStep != hints.Length) return null;
        var anchor = IsCatacombPit ? CatacombPitAnchor : MapAnchors.GetValueOrDefault(level);
        return anchor != null && canMarkTile?.Invoke(level, anchor.Tile) == true ? anchor : null;
    }

    internal void RefreshMapButton()
    {
        var anchor = GetMarkableAnchor();
        mapButton.Content = anchor == null ? null : L(anchor.German, anchor.English);
        mapButton.Visibility = anchor == null ? Visibility.Collapsed : Visibility.Visible;
        if (anchor == null) clearMarker?.Invoke();
    }

    private void RevealNext()
    {
        if (CurrentSteps is not { } hints || nextStep >= hints.Length) return;
        var hint = hints[nextStep++];
        AppendHintText($"{nextStep}. {L(hint.German, hint.English)}");
        reveal.IsEnabled = nextStep < hints.Length;
        RefreshMapButton();
        reveal.Content = reveal.IsEnabled ? L("Nächsten Hinweis zeigen", "Show next hint") : L("Alle Hinweise angezeigt", "All hints revealed");
    }

    private void AppendHintText(string text) => steps.Children.Add(new TextBlock
        { Text = text, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) });
}
