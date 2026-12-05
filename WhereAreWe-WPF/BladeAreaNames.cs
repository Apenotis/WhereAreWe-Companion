
namespace WhereAreWe.Wpf;

internal static class BladeAreaNames
{
    internal static readonly string[] Towns=
    [
        "", "Thorwal","Serske","Breida","Peilinen","Rovamund","Nordvest","Kravik","Skelellen","Merske",
        "Efferdun","Tjoila","Rukian","Angbodirtal","Auplog","Vilnheim","Bodon","Oberorken","Phexcaer","Groenvelden",
        "Felsteyn","Einsiedlersee","Orkanger","Clanegh","Liskor","Thoss","Tjanset","Ala","Orvil","Overthorn",
        "Rovik","Hjalsingor","Guddasunden","Kord","Treban","Aryn","Runinshaven","Ottarje","Skjal","Prem",
        "Daspota","Rybon","Ljasdahl","Varnheim","Vaermhag","Tyldon","Vidsand","Brendhil","Manrin","F\u00e4hrstation Tjoila",
        "F\u00e4hre Angbodirtal","Hjallander Hof","Leuchtturm Runin"
    ];

    private static readonly (string De,string En)[] Dungeons=
    [
        ("",""),("Totenschiff","Ship of Death"),("Verfallene Herberge","Tumbledown Inn"),
        ("Spinnenh\u00f6hle","Cave of the Spiders"),("Wolfsbau","Wolf's Lair"),("H\u00f6hle","Cave"),
        ("H\u00f6hle","Cave"),("Ruine","Ruins"),("H\u00f6hle","Cave"),("Gew\u00f6lbe","Vault"),
        ("H\u00f6hle","Cave"),("Piratenh\u00f6hle","Pirates' Cave"),("Verlies","Dungeon"),
        ("Verlassene Mine","Abandoned Mine"),("Alte Zwingfeste","Old Fortress"),("Burgruine","Ruined Castle")
    ];

    private static string Town(int id,bool english)=>id>0&&id<Towns.Length?Towns[id]:(english?"Town ":"Ort ")+id;

    internal static string Name(int area,bool dungeon,bool english)
    {
        if(!dungeon)
            return english ? area switch
            {
                15=>"Vilnhome",17=>"Upper Orcam",21=>"Hermit's Lake",43=>"Varnhome",49=>"Tjoila Ferry Station",
                50=>"Angbodirtal Ferry Station",51=>"Hjalland Farm",52=>"Runin Lighthouse",_=>Town(area,true)
            } : Town(area,false);
        int id=(area-1000)/16, floor=(area-1000)%16+1;
        string title=id>0&&id<Dungeons.Length?(english?Dungeons[id].En:Dungeons[id].De):"Dungeon "+id;
        return title+" \u00b7 "+(english?"Level ":"Ebene ")+floor;
    }
}

