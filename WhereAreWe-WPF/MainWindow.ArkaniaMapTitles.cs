#nullable enable

namespace WhereAreWe.Wpf;

public partial class MainWindow
{
    // Bilingual live map names are interface text; the map-book hint language is
    // an independent preference for reference content, not a game UI setting.
    private bool MapTitleUsesEnglish(LevelMap map) =>
        game is Game.Mm3 or Game.Xeen || map.NoteProfile is LandsOfLoreSave.Profile or SchicksalsklingeDosLive.Profile
            or SternenschweifDosLive.Profile or RivaDosLive.Profile
            ? settings.EnglishUi : settings.EnglishNotes;
}
