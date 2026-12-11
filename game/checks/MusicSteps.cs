using DiscGalaxy.Core;

namespace DiscGalaxy.Game.Checks;

/// <summary>
/// The music part of the shell flow check: on every screen the router's music player has moved to the track
/// game/data/music.json names for it, and that track plays when its file is there.
/// </summary>
public sealed class MusicSteps
{
    private readonly ScreenRouter _router;

    private MusicCatalog? _catalog;

    public MusicSteps(ScreenRouter router)
    {
        _router = router;
    }

    public bool Prepare()
    {
        var catalog = DataFiles.LoadMusic();
        _catalog = catalog.Value;
        return CheckTools.Report(catalog.IsSuccess, $"Music: the data loads ({catalog.Error ?? $"{catalog.Value?.Tracks.Count} tracks"}).");
    }

    public bool Expect(Screen screen)
    {
        var music = _router.Music;
        var expected = _catalog?.TrackFor(screen)?.Id;
        if (music is null || music.CurrentTrack != expected)
        {
            return CheckTools.Report(false, $"Music: on {screen} the track is {music?.CurrentTrack ?? "none"}, expected {expected ?? "none"}.");
        }

        if (music.HasFile && !music.IsPlaying)
        {
            return CheckTools.Report(false, $"Music: on {screen} the track {expected} has a file but does not play.");
        }

        var how = expected is null ? "no music" : music.HasFile ? "playing" : "silent, no file yet";
        return CheckTools.Report(true, $"Music: on {screen} the track is {expected ?? "none"} ({how}).");
    }
}
