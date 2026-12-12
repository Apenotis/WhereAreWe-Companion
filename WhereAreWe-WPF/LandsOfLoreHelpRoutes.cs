#nullable enable
namespace WhereAreWe.Wpf;

internal static class LandsOfLoreHelpRoutes
{
    internal enum Leg { UpperBranch, Descent, ReturnToLair, Audience }
    internal sealed record Step(Leg Leg,int Area,int NextArea,string Nudge,string Detail,string Solution,
        IReadOnlyList<int> Anchors,bool ChooseDiscoveredBranch=false);

    // GOG CD LEVEL7/8/9.CMZ: type 23 = up, 24 = down. On level 8 the
    // isolated lair corridor contains the six blocks below; INF block 254
    // and its native legend identify the audience. No quest flags guessed.
    internal static Leg? Resolve(int area,int party) => area switch
    {
        7=>Leg.UpperBranch,
        8 when party is 218 or 219 or 220 or 252 or 253 or 254=>Leg.Audience,
        8=>Leg.Descent,
        9=>Leg.ReturnToLair,
        _=>null
    };

    internal static Step Describe(Leg leg,bool en)
    {
        string Text(string de,string english)=>en?english:de;
        return leg switch
        {
            Leg.UpperBranch=>new(leg,7,8,
                Text("Das Rätsel geht auf der nächsten Höhlenebene weiter.","This puzzle continues on the next cave level."),
                Text("Wenn du die Gabe für das Drarakel dabeihast, nimm die Treppe nach unten in deinem gewählten Gang.",
                     "With the Draracle's offering in hand, take the stairs down along your chosen branch."),
                Text("Auf Ebene 3 geht die Suche weiter. Kehre einfach zu diesem Hinweis zurück.",
                     "Continue on Cave Level 3. This same hint will show the next leg."),
                [124,207,495],true),
            Leg.Descent=>new(leg,8,9,
                Text("Die Audienz erreichst du nicht direkt von diesem Abschnitt aus.","The audience cannot be reached directly from this section."),
                Text("Suche die Treppe im südöstlichen Höhlenabschnitt nach unten. Der Umweg führt über Ebene 4.",
                     "Look for the southeastern stairs down. The route leads through Cave Level 4."),
                Text("Nimm diese Treppe nach unten und folge auf Ebene 4 dem nächsten Abschnitt des Hinweises.",
                     "Take these stairs down, then follow the next leg on Cave Level 4."),
                [509]),
            Leg.ReturnToLair=>new(leg,9,8,
                Text("Der tiefste Teil der Höhlen ist nicht dein Ziel. Suche einen anderen Aufstieg.",
                     "The deepest part of the caves is not your destination. Look for another way up."),
                Text("Die Treppe im Nordosten führt hinauf in den abgetrennten Bereich auf Ebene 3.",
                     "The northeastern stairs lead up to the separated section on Cave Level 3."),
                Text("Nimm dort die Treppe nach oben zur Audienz. Geh nicht über die südliche Eingangstreppe zurück.",
                     "Take these stairs up to the audience. Do not retrace your steps via the southern entrance."),
                [218]),
            _=>new(leg,8,0,
                Text("Du bist im abgetrennten Höhlenabschnitt angekommen. Hier geht der Hinweis weiter.",
                     "You've reached the separated cave section. Continue here."),
                Text("Suche im kurzen Gang nach dem Torbogen. Deine Gabe ist für die Audienz bestimmt.",
                     "Look for the arch in the short corridor. Your offering is for the audience."),
                Text("Klicke auf den Torbogen, lege den Silberkelch oder den juwelenbesetzten Dolch auf den Altar und nimm die Rätselformel mit.",
                     "Click the arch, place the Silver Goblet or Jeweled Dagger on the altar and take the riddle scroll."),
                [254])
        };
    }

    internal static int? SelectKnownExit(IReadOnlyList<int> exits,IReadOnlySet<int> explored,int party) =>
        exits.Where(explored.Contains)
            .OrderBy(t=>party<0?0:Math.Abs(t%32-party%32)+Math.Abs(t/32-party/32))
            .Select(t=>(int?)t).FirstOrDefault();
}
