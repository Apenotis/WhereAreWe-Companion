#nullable enable
namespace WhereAreWe.Wpf;

internal static class DarkMoonOfflineWalkthrough
{
    internal sealed record Guide(string German, string English)
    {
        internal string Text(bool english) => english ? English : German;
    }

    // Original, concise main-route guidance. No third-party prose, maps or illustrations.
    // Keyed by level and chapter: Catacombs III and IV share a mapper level.
    private static readonly IReadOnlyDictionary<(int, int), Guide> Guides = new Dictionary<(int, int), Guide>
    {
        [(4,14)] = new(
            "Erkunde den Wald und sprich mit der alten Frau, wenn du ihr begegnest. Bitte sie um Auskunft über den Tempel und nimm die Führung zum Eingang an. Du kannst den Tempeleingang auch selbst finden. Vor dem Betreten lohnt ein eigener Spielstand.",
            "Explore the forest and speak to the older woman if you meet her. Ask about the temple and accept her offer to guide you to the entrance. You can also find the temple entrance on your own. Keep a separate save before entering."),
        [(5,15)] = new(
            "Der Empfang ist keine sichere Raststätte. Beim Versuch, die bewachte Westtür zu passieren, werden die Priester feindlich und können den Rückweg schließen. Räum den Zugang zu den Katakomben frei. Für den späteren Aufstieg brauchst du die vier Windhörner aus den Katakomben: Benutze sie am Siegel, bevor du den Silberturm betrittst.",
            "Do not count on the reception hall as a safe resting spot. Trying to pass the guarded west door turns the priests hostile and can close the way back. Clear the route down into the catacombs. To go upstairs later, bring the four Wind horns back from the catacombs and use them at the seal blocking the Silver Tower."),
        [(1,17)] = new(
            "Hebe graue Schlüssel für die passenden Schlösser auf und nimm das Nordwind-Horn mit. Eine Tür mit Rückstellplatte bleibt offen, wenn ein entbehrlicher Gegenstand auf der Platte liegt; opfere dafür keinen Schlüssel. Beim getrennten Grubenrätsel schließt der Hebel an der Ostwand die Grube, doch die Platte dahinter öffnet sie wieder. Steige anschließend in die zweite Katakombenebene hinab.",
            "Keep Grey Keys for matching locks and take the Northwind horn. If a door shuts behind you, try leaving a spare item on its pressure plate; don't waste a key as a weight. At the separate pit puzzle, the lever on the east wall closes the pit, but the plate beyond it opens it again. Continue down to the second catacomb level."),
        [(2,20)] = new(
            "Such hinter den Darkmoon-Schlössern nach dem Ostwind-Horn; es liegt in einer westlichen Nische. Den Hebel des Feuerballgangs betätigst du am besten mit freiem Rückweg: Ziehen, zurücktreten, dann die Nische auf den Totenkopfschlüssel prüfen. Nimm die Treppe in die dritte Ebene, sobald du das Horn hast.",
            "Look behind the Dark Moon locks for the East Wind horn in a niche in the west wall. Leave yourself room to retreat at the fireball lever: pull it, step back, then search the niche for the Skull Key. Take the stairs to the third level after collecting the horn."),
        [(3,22)] = new(
            "Im Drehgang hilft der Knopf an der Nordwand: Schalte ihn vor dem Durchqueren aus. Dunkle und spinnenverzierte Schlösser brauchen jeweils ihren eigenen Schlüssel. Nimm das Südwind-Horn aus der Ostnische mit und nutze die abwärtsführende Treppe, um auch den vierten Wind aus dem Unterbereich zu holen.",
            "Disable the spinning corridor with its north-wall button before crossing. Dark Moon and Spider locks each require their own key. Collect the South Wind horn from the east-wall niche, then take the downward stairs to recover the fourth horn from the sub-area."),
        [(3,26)] = new(
            "Speichere vor dem Abstieg getrennt. Gehe durch die feuchten Gänge des Unterbereichs bis zum Westwind-Horn und nimm es mit. Kehre auf demselben Weg zur dritten Ebene und dann zum Tempel zurück. Verwende alle vier Hörner am blockierten Zugang zum Silberturm.",
            "Make a separate save before descending. Search the damp sub-area for the West Wind horn and take it with you. Backtrack to Catacombs III and then to the temple. Use all four horns at the blocked entrance to the Silver Tower."),
        [(6,26)] = new(
            "Die Tempelquartiere sind ein Knotenpunkt. Ein Bett birgt einen Kupferschlüssel. Den Zugang zum Azurturm öffnet das Darkmoon-Zeichen, das du am Ende des Silberturms bekommst. Für den späteren Weg zum Purpurturm halte den Purpurschlüssel und alle Talon-Teile bereit. Setze keines der drei Teile in die Gravur ein, solange dir ein Stück fehlt.",
            "The Temple Mezzanine connects the major routes. Search a bed for a Copper Key. The Azure Tower route needs the Mark of Darkmoon from the end of the Silver Tower. For the later Crimson Tower route, keep the Crimson Key and all three Talon pieces. Do not feed any piece into the carving until you have the full set."),
        [(7,30)] = new(
            "Bewege dich über Lichtplatten möglichst in ihren dunklen Phasen. Der Auslöser am Ende der Lichtspur räumt die östliche Barriere weg; bleib dort nicht auf den Platten im Kampf stehen. Nimm die Schlüssel der Mantiskrieger mit, und heb Feuerkugeln (Sphere of Fire) für später auf. Hinter dem Lichtfeld lässt sich das Blinken per Hebel abschalten. Arbeite dich anschließend durch die Wespenpassage zur nächsten Treppe.",
            "Step onto the light pads during their dark phases where possible. The trigger near the end of the light path removes the eastern barrier; get off the pads instead of fighting on them. Keep the keys dropped by mantis warriors and save Spheres of Fire for later. Beyond the light field, a lever can turn off the blinking pads. Continue through the wasp section to the next stairs."),
        [(8,34)] = new(
            "Bei den nummerierten Türen am Anfang ist II die richtige Wahl. Wenn ein sprechender Mund seine Ansage beendet, verlasse seine Schusslinie. Suche die weiteren Münder auf und löse ihre Ansagen aus, statt nur mit Kraft nach einem Ausgang zu suchen. Sammle die fallengelassenen Schlüssel ein und nutze den geöffneten Weg zur dritten Ebene.",
            "Choose door II at the initial set of numbered doors. When a magic mouth finishes speaking, step out of its firing lane. Find the other mouths and trigger their speeches rather than trying to force your way out. Collect dropped keys and use the opened route to the third level."),
        [(9,38)] = new(
            "Untersuche nach einem Teleportsprung die handförmigen Wandregale. Du brauchst vier Darkmoon-Schlüssel für vier getrennte Schlösser an derselben Tür. Speichere vor dem Bereich mit den beiden Betrachtern. Setze danach eine Hand auf den Abdruck am Sockel: Du erhältst das Darkmoon-Zeichen und erwachst unten im Tempel.",
            "After teleporting, look for hand-shaped wall shelves. Collect four Dark Moon Keys: each opens one of the four locks controlling the same door. Save before entering the room with two beholders. Afterwards use the handprint pedestal to take the Mark of Darkmoon; the party wakes up back in the temple."),
        [(10,42)] = new(
            "Nutze das Darkmoon-Zeichen in den Tempelquartieren, um bis hierher zu gelangen. Halte die Platte mit einem gewöhnlichen Gegenstand unten und drücke dann den Schalter an der Südwand. So bleibt der Schalter erreichbar, während du den Teleporter aktivierst. Nimm die Treppe zur zweiten Ebene und behalte auffällig polierte Schilde.",
            "Use the Mark of Darkmoon in the Temple Mezzanine to reach this tower. Weigh down the plate with an ordinary item, then press the south-wall button. Keeping weight on the plate lets you reach the control and activate the teleporter. Take the stairs to the second level and keep any polished shields you find."),
        [(11,44)] = new(
            "Die drei roten Edelsteine für Körper, Herz und Seele gehören gemeinsam zur Wandgravur. Heb außerdem den Purpurschlüssel auf und sammle polierte Chromschilde. Das Auge von Talon öffnet hier eine Tür: Setze es in die Vertiefung und nimm es sofort wieder mit, denn es gehört später in das Talon-Siegel der Tempelquartiere.",
            "Fit the three red gems for Body, Heart and Soul into the wall engraving. Pick up the Crimson Key and collect polished chrome shields along the way. The Eye of Talon opens a door here: put it in the recess, then take it back immediately for the Talon seal in the Temple Mezzanine."),
        [(12,50)] = new(
            "Die durchsichtige Blockade vor der Treppe hat zwei verschiedene Schlösser. Besorge einen Muschel- und einen Kristallschlüssel und verwende beide an den passenden Stellen. Suche im seitlichen Abschnitt nach fehlenden Schlüsseln und Chromschilden. Nimm vor dem Weitergehen auch das Sternenfeuerzepter mit, wenn du es erreichst. Verlass die Ebene nicht endgültig, bevor du sechs Schilde hast.",
            "The transparent barrier at the stairs has two different locks. Recover a Shell Key and a Crystal Key and use each on its matching lock. Check the adjoining section for any missing keys and chrome shields. Take the Starfire Sceptre if you reach it. Do not leave this floor for good before you have six shields."),
        [(13,54)] = new(
            "Setze alle sechs polierten Chromschilde in getrennte Wandgravuren, um die Nordtür zu öffnen; nimm sie danach wieder mit. Locke im Labyrinth Medusen auf die Platten und halte sie dort fest; lose Gegenstände genügen an dieser Stelle nicht. Sammle das Heft von Talon sowie den Steindolch. Halte beides fest, ehe du weiter Richtung Dran und in die Grube zum Gefängnis gehst.",
            "Hang the six polished chrome shields in separate wall carvings to open the north door, then retrieve them. Lure medusae onto the plates in the maze and keep them there; loose items won't do in this puzzle. Collect the Hilt of Talon and the Stone Dagger. Carry both before pressing on towards Dran and the pit down to the prison."),
        [(14,58)] = new(
            "Sprich mit dem König der Frostriesen und nimm danach die Zunge von Talon auf. Am Wandportal bringt dich der Steindolch zurück in die Tempelquartiere; das Steinjuwel führt stattdessen in Katakomben III. Für den Hauptweg kehrst du mit Auge, Heft und Zunge zu den Tempelquartieren zurück.",
            "Talk to the Frost Giant King and pick up Talon's Tongue afterwards. At the wall portal, the Stone Dagger returns you to the Temple Mezzanine; the Stone Gem goes to Catacombs III instead. For the main route, return to the Mezzanine with the Eye, Hilt and Tongue."),
        [(15,60)] = new(
            "Öffne in den Tempelquartieren das Purpurschloss und setze alle drei Talon-Teile in die Gravur ein. Im Turm nimm Purpurringe von besiegten Gegnern mit: Sie öffnen die passenden runden Wandöffnungen. Im Raum mit beweglichen Wänden hilft Erkunden statt einer festen Schrittfolge. Im letzten Abschnitt stell beide roten Scheiben jeweils gleich: Kerben beide rechts, beide unten oder beide oben öffnen unterschiedliche Wege. Setze zwei Feuerkugeln in die vorgesehenen Nischen. Zieh am freigelegten Wandring, um aufzusteigen.",
            "Open the crimson lock in the Temple Mezzanine and fit all three Talon pieces into the carving. In the tower keep Crimson Rings from defeated enemies for the matching round wall openings. In the moving-wall room, explore rather than following a fixed sequence of steps. Near the end, match the two red discs: both notches right, both down, or both up open different passages. Put two Spheres of Fire in the matching recesses. Pull the exposed wall ring to go up."),
        [(16,64)] = new(
            "Wirke Magie bannen auf beide dreieckigen Nischen, damit die Osttür aufgeht. Speichere vor der Treppe hinter der Tür: Dahinter gibt es keinen einfachen Rückweg. Dran Draggore wechselt nach dem ersten Sieg in Drachengestalt. Wenn du das Sternenfeuerzepter hast, halte es für zeitweisen Schutz vor Feuer bereit. Weiche seitlich aus und greife in den Pausen an.",
            "Cast Dispel Magic on both triangular niches to open the east door. Save before taking the stairs beyond it; there is no easy way back. Dran Draggore becomes a dragon after his first defeat. If you have the Starfire Sceptre, ready it for temporary protection from fire. Sidestep and attack in the gaps.")
    };

    internal static int Count => Guides.Count;

    internal static Guide For(DarkMoonClueBookWindow.Chapter chapter) => Guides[(chapter.Level, chapter.Page)];
}
